"""Contratos cerrados: consultas por origen, ninguna escritura remota en POS."""
import hashlib
import json
import uuid
from datetime import datetime

FIELDS={'event_id','device_id','sequence','truck_id','reference','type','schema_version','occurred_utc','payload','payload_hash'}
LIMIT=10**12


def fields(value,expected):
    if type(value) is not dict or set(value)!=set(expected.split()):
        raise ValueError('FIELDS')


def integer(value,low=0,high=LIMIT):
    if type(value) is not int or not low<=value<=high:
        raise ValueError('INTEGER')


def identifier(value):
    if type(value) is not str or str(uuid.UUID(value))!=value or uuid.UUID(value).int==0:
        raise ValueError('UUID')


def text(value,size):
    if type(value) is not str or not 1<=len(value)<=size or not value.strip() or '\0' in value:
        raise ValueError('TEXT')


def tax(p):
    if p['treatment'] not in ('AFECTA','EXENTA','NO_AFECTA','SIN_CLASIFICAR'):
        raise ValueError('TREATMENT')
    integer(p['rate_bp'],0,10000)
    if p['treatment']!='AFECTA' and p['rate_bp']!=0:
        raise ValueError('RATE')


def sale(p,e):
    fields(p,'total lines business_date zone'+(' payment' if e['schema_version']==2 else ''))
    if type(p['lines']) is not list or not 1<=len(p['lines'])<=100:
        raise ValueError('LINES')
    integer(p['total'],1)
    total=0
    for line in p['lines']:
        fields(line,'code price quantity treatment rate_bp')
        text(line['code'],40);integer(line['price'],1,10**9);integer(line['quantity'],1,999);tax(line)
        total+=line['price']*line['quantity']
    if total!=p['total']:
        raise ValueError('TOTAL')
    day=datetime.strptime(p['business_date'],'%Y-%m-%d').date()
    stamp=datetime.fromisoformat(e['occurred_utc'].replace('Z','+00:00'))
    if p['zone']!='Pacific SA Standard Time' or abs((day-stamp.date()).days)>1:
        raise ValueError('BUSINESS_DATE')
    payment=p.get('payment')
    if payment is not None:
        base_pay={'shift_id','cash','card','transfer','received'}
        ext_pay=base_pay|{'debit','credit'}
        if type(payment) is not dict or set(payment) not in (base_pay,ext_pay):
            raise ValueError('FIELDS')
        identifier(payment['shift_id'])
        for key in ('cash','card','transfer','received'): integer(payment[key])
        if payment['cash']+payment['card']+payment['transfer']!=total or payment['received']<payment['cash'] or payment['cash']==0 and payment['received']!=0:
            raise ValueError('PAYMENT')
        if 'debit' in payment:
            integer(payment['debit']);integer(payment['credit'])
            if payment['debit']+payment['credit']!=payment['card']:
                raise ValueError('PAYMENT_CARD_SPLIT')


def validate_event(e,device):
    if type(e) is not dict or set(e)!=FIELDS or not device or e['device_id']!=device['device_id'] or e['truck_id']!=device['truck_id']:
        raise ValueError('ORIGIN')
    for key in ('event_id','device_id','truck_id','reference'): identifier(e[key])
    integer(e['sequence'],1,2**63-1);integer(e['schema_version'],1,2)
    text(e['occurred_utc'],40)
    stamp=datetime.fromisoformat(e['occurred_utc'].replace('Z','+00:00'))
    if stamp.utcoffset() is None or stamp.utcoffset().total_seconds()!=0:
        raise ValueError('UTC')
    if type(e['payload']) is not str or len(e['payload'].encode())>65536 or type(e['payload_hash']) is not str or hashlib.sha256(e['payload'].encode()).hexdigest()!=e['payload_hash']:
        raise ValueError('HASH')
    p=json.loads(e['payload'])
    if e['type']=='SALE_CONFIRMED':
        sale(p,e);return
    if e['schema_version']!=1:
        raise ValueError('VERSION')
    if e['type']=='PRODUCT_SNAPSHOT':
        fields(p,'product_id code name price revision active sale_type treatment rate_bp')
        identifier(p['product_id']);text(p['code'],40);text(p['name'],120);text(p['sale_type'],80)
        integer(p['price'],1,10**9);integer(p['revision'],1,2**31-1);tax(p)
        if type(p['active']) is not bool: raise ValueError('ACTIVE')
    elif e['type']=='STOCK_MOVEMENT':
        fields(p,'movement_id local_id product_id code delta balance kind source_reference sale_id position')
        for key in ('movement_id','local_id','product_id','source_reference'): identifier(p[key])
        if p['movement_id']!=e['reference'] or p['local_id']!=e['truck_id']:
            raise ValueError('STOCK_ORIGIN')
        text(p['code'],40);integer(p['delta'],-LIMIT,LIMIT);integer(p['balance'],-LIMIT,LIMIT)
        if p['kind'] not in ('INIT','IN','OUT','ADJUST','SALE','WASTE','VOID_RETURN'):
            raise ValueError('STOCK_KIND')
        if p['kind']=='SALE':
            identifier(p['sale_id']);integer(p['position'],0,99)
            if p['delta']>=0 or p['source_reference']!=p['sale_id']: raise ValueError('STOCK_SALE')
        elif p['kind']=='VOID_RETURN':
            identifier(p['sale_id']);integer(p['position'],0,99)
            if p['delta']<=0: raise ValueError('STOCK_VOID_RETURN')
        elif p['sale_id']!='' or p['position']!=-1:
            raise ValueError('STOCK_REFERENCE')
        if p['kind'] in ('IN','OUT','WASTE','ADJUST') and (p['delta']==0 or p['kind']=='IN' and p['delta']<0 or p['kind'] in ('OUT','WASTE') and p['delta']>0):
            raise ValueError('STOCK_SIGN')
        if p['kind']=='INIT' and p['delta']<0: raise ValueError('STOCK_INIT')
    elif e['type']=='SALE_VOIDED':
        fields(p,'void_id sale_id reason restored_stock cash_compensation cash_amount')
        identifier(p['void_id']);identifier(p['sale_id'])
        if p['void_id']!=e['reference']: raise ValueError('VOID_REF')
        text(p['reason'],200)
        if len(p['reason'].strip())<3: raise ValueError('VOID_REASON')
        if type(p['restored_stock']) is not bool: raise ValueError('VOID_STOCK')
        if p['cash_compensation'] not in ('NONE','SHIFT_OPEN_OUT','SHIFT_CLOSED_MANUAL_ADJUSTMENT'): raise ValueError('VOID_CASH_COMP')
        integer(p['cash_amount'])
    elif e['type']=='CASH_OPEN':
        fields(p,'shift_id opening');identifier(p['shift_id']);integer(p['opening'])
        if p['shift_id']!=e['reference']: raise ValueError('SHIFT')
    elif e['type']=='CASH_MOVEMENT':
        fields(p,'shift_id kind amount');identifier(p['shift_id']);integer(p['amount'],1)
        if p['kind'] not in ('IN','OUT'): raise ValueError('CASH_KIND')
    elif e['type']=='CASH_CLOSE':
        base_close=set('shift_id opening gross sales cash card transfer entries exits expected counted difference'.split())
        ext_close=base_close|{'debit','credit'}
        if type(p) is not dict or set(p) not in (base_close,ext_close):
            raise ValueError('FIELDS')
        identifier(p['shift_id'])
        for key in ('opening','counted'): integer(p[key])
        for key in ('gross','sales','cash','card','transfer','entries','exits'): integer(p[key],0,2**63-1)
        integer(p['expected'],-(2**63-1),2**63-1);integer(p['difference'],-(2**63-1),2**63-1)
        if p['gross']!=p['cash']+p['card']+p['transfer'] or p['expected']!=p['opening']+p['cash']+p['entries']-p['exits'] or p['difference']!=p['counted']-p['expected']:
            raise ValueError('CLOSE_TOTAL')
        if 'debit' in p:
            integer(p['debit'],0,2**63-1);integer(p['credit'],0,2**63-1)
            if p['debit']+p['credit']>p['card']:
                raise ValueError('CLOSE_CARD_SPLIT')
    elif e['type']=='PURCHASE_RECORDED':
        fields(p,'purchase_id local_code supplier_id supplier_name doc_type folio issue_date tax_period net vat total evidence_ref review_status')
        identifier(p['purchase_id'])
        if p['purchase_id']!=e['reference']: raise ValueError('PURCHASE_REF')
        text(p['local_code'],40);text(p['supplier_id'],40);text(p['supplier_name'],120);text(p['folio'],40)
        if p['doc_type'] not in ('FACTURA_AFECTA','FACTURA_EXENTA','BOLETA','BOLETA_COMPRA','NOTA_CREDITO','NOTA_DEBITO','OTRO','OTRO_RESPALDO'):
            raise ValueError('PURCHASE_DOCTYPE')
        datetime.strptime(p['issue_date'],'%Y-%m-%d');datetime.strptime(p['tax_period'],'%Y-%m')
        integer(p['net']);integer(p['vat']);integer(p['total'],1)
        if p['net']+p['vat']!=p['total']: raise ValueError('PURCHASE_TOTAL')
        if type(p['evidence_ref']) is not str or len(p['evidence_ref'])>200 or '\0' in p['evidence_ref']: raise ValueError('PURCHASE_EVIDENCE')
        if p['review_status']!='REGISTRADO': raise ValueError('PURCHASE_STATUS')
    elif e['type']=='PURCHASE_REVIEWED':
        fields(p,'purchase_id revision review_status evidence_ref note actor')
        identifier(p['purchase_id']);integer(p['revision'],2,2**31-1)
        if p['review_status'] not in ('PENDIENTE','POTENCIAL','RECHAZADO','VALIDADO_CON_RESPALDO'):
            raise ValueError('PURCHASE_STATUS')
        if type(p['evidence_ref']) is not str or len(p['evidence_ref'])>200 or '\0' in p['evidence_ref']: raise ValueError('PURCHASE_EVIDENCE')
        if p['review_status']=='VALIDADO_CON_RESPALDO': text(p['evidence_ref'],200)
        text(p['note'],240);text(p['actor'],80)
    elif e['type']=='PURCHASE_VOIDED':
        fields(p,'purchase_id revision reason actor')
        identifier(p['purchase_id']);integer(p['revision'],2,2**31-1)
        text(p['reason'],240);text(p['actor'],80)
    else:
        raise ValueError('TYPE')


def claim(e):
    p=json.loads(e['payload'])
    if e['type']=='CASH_CLOSE': return 'CLOSE:'+p['shift_id']
    if e['type']=='SALE_VOIDED': return 'VOID:'+p['sale_id']
    if e['type']=='PURCHASE_RECORDED': return 'PURCHASE:'+p['purchase_id']
    if e['type']=='PURCHASE_REVIEWED': return 'PURCHASE_REV:'+p['purchase_id']+':'+str(p['revision'])
    if e['type']=='PURCHASE_VOIDED': return 'PURCHASE_VOID:'+p['purchase_id']
    if e['type']=='STOCK_MOVEMENT' and p['kind']=='INIT': return 'INIT:'+p['product_id']
    if e['type']=='STOCK_MOVEMENT' and p['kind']=='SALE': return 'STOCKSALE:'+p['sale_id']+':'+str(p['position'])
    if e['type']=='PRODUCT_SNAPSHOT': return 'PRODUCT:'+p['product_id']+':'+str(p['revision'])
    return e['type']+':'+e['reference']
