"""Resumen de lectura. Compras/regimen real no validados: pago y credito siempre null."""
import calendar
import ctypes
from datetime import datetime,date,timezone
from decimal import Decimal,ROUND_HALF_UP
import json
from functools import lru_cache


class SystemTime(ctypes.Structure):
    _fields_=[(name,ctypes.c_ushort) for name in ('year','month','weekday','day','hour','minute','second','millisecond')]


class DynamicZone(ctypes.Structure):
    _fields_=[('bias',ctypes.c_long),('standard_name',ctypes.c_wchar*32),('standard_date',SystemTime),('standard_bias',ctypes.c_long),('daylight_name',ctypes.c_wchar*32),('daylight_date',SystemTime),('daylight_bias',ctypes.c_long),('key',ctypes.c_wchar*128),('disabled',ctypes.c_ubyte)]


@lru_cache(maxsize=1)
def chile_zone():
    kernel=ctypes.WinDLL('kernel32',use_last_error=True);advapi=ctypes.WinDLL('advapi32',use_last_error=True);zone=DynamicZone()
    advapi.EnumDynamicTimeZoneInformation.argtypes=[ctypes.c_ulong,ctypes.POINTER(DynamicZone)]
    kernel.SystemTimeToTzSpecificLocalTimeEx.argtypes=[ctypes.POINTER(DynamicZone),ctypes.POINTER(SystemTime),ctypes.POINTER(SystemTime)]
    for i in range(256):
        rc=advapi.EnumDynamicTimeZoneInformation(i,ctypes.byref(zone))
        if rc!=0:break
        if zone.key=='Pacific SA Standard Time':
            return zone
    raise ValueError('CHILE_ZONE_UNAVAILABLE')


def chile_today():
    zone=chile_zone();kernel=ctypes.WinDLL('kernel32',use_last_error=True)
    kernel.SystemTimeToTzSpecificLocalTimeEx.argtypes=[ctypes.POINTER(DynamicZone),ctypes.POINTER(SystemTime),ctypes.POINTER(SystemTime)]
    now=datetime.now(timezone.utc);utc=SystemTime(now.year,now.month,0,now.day,now.hour,now.minute,now.second,0);local=SystemTime()
    if not kernel.SystemTimeToTzSpecificLocalTimeEx(ctypes.byref(zone),ctypes.byref(utc),ctypes.byref(local)):raise ValueError('CHILE_CLOCK')
    return date(local.year,local.month,local.day)


def tax(gross,rate=1900):return int((Decimal(gross)*rate/Decimal(10000+rate)).quantize(Decimal(1),rounding=ROUND_HALF_UP))


def summarize(db,report,start=None,end=None,truck=None):
    today=chile_today()
    start=date.fromisoformat(start) if start else today.replace(day=1)
    end=date.fromisoformat(end) if end else today.replace(day=calendar.monthrange(today.year,today.month)[1])
    if start.year<2000 or end.year>2099 or end<start or (end-start).days>3660:raise ValueError('PERIOD')
    if truck and truck not in ('FoodTruck01','FoodTruck02','FoodTruck03'):raise ValueError('TRUCK')
    selected=[t for t in report['trucks'] if not truck or t['label']==truck]
    result=dict(start=start.isoformat(),end=end.isoformat(),generated_utc=report['as_of_utc'],scope=truck or 'Tres food trucks: operaciones recibidas',sales=0,total=0,taxable=0,exempt=0,non_taxable=0,unknown=0,known_vat=0,hypothetical_unknown_19=0,purchase_credit=None,approximate_due=None,reserve=None,regime='SIN_VALIDAR',realtime=False)
    result.update(daily={},monthly={},by_truck={},payments={'cash':0,'card':0,'transfer':0,'unreported':0})
    for t in selected:
        for row in db.execute("SELECT payload FROM events WHERE type='SALE_CONFIRMED' AND device_id=?",(t['device_id'],)):
            p=json.loads(row['payload'])
            if not start.isoformat()<=p['business_date']<=end.isoformat():continue
            result['total']+=p['total'];result['sales']+=1;groups={};unknown=0
            for field,key in (('daily',p['business_date']),('monthly',p['business_date'][:7]),('by_truck',t['label'])):
                result[field][key]=result[field].get(key,0)+p['total']
            if p.get('payment'):
                for key in ('cash','card','transfer'):result['payments'][key]+=p['payment'][key]
            else:result['payments']['unreported']+=p['total']
            for line in p['lines']:
                gross=line['price']*line['quantity'];kind=line['treatment']
                key={'AFECTA':'taxable','EXENTA':'exempt','NO_AFECTA':'non_taxable','SIN_CLASIFICAR':'unknown'}[kind];result[key]+=gross
                if kind=='AFECTA':groups[line['rate_bp']]=groups.get(line['rate_bp'],0)+gross
                if kind=='SIN_CLASIFICAR':unknown+=gross
            result['known_vat']+=sum(tax(gross,rate) for rate,gross in groups.items());result['hypothetical_unknown_19']+=tax(unknown)
    result['sync_complete']=len(selected)==(1 if truck else 3) and all(t['stream_complete'] and t['status']=='AL_DIA_SEGUN_ULTIMO_INFORME' and not t['entity_conflicts'] for t in selected)
    result['incomplete']=not result['sync_complete'] or result['unknown']>0
    if not result['incomplete']:result['reserve']=result['known_vat']
    result['warning']=('Estimación incompleta. ' if result['incomplete'] else '')+('Faltan ventas por clasificar. ' if result['unknown'] else '')+('Este local aún no ha enviado sus últimas operaciones o la información es antigua. ' if not result['sync_complete'] else '')+'Compras y antecedentes tributarios sin validar: IVA a pagar no determinado. Reserva orientativa, no monto definitivo del SII.'
    return result


def csv_summary(value):
    import csv,io
    output=io.StringIO(newline='');writer=csv.writer(output,delimiter=';')
    writer.writerow(['Campo','Valor'])
    for key,v in value.items():writer.writerow([key,'NO DETERMINADO' if v is None else v])
    return '\ufeff'+output.getvalue()
