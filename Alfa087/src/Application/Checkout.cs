using System;
using System.Collections.Generic;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;

namespace DondeMonin.Alfa01.Application
{
    public sealed class Checkout
    {
        readonly ISaleStore store;
        readonly IntentJournal journal;
        readonly IErrorLog log;
        public SaleRequest Pending { get; private set; }
        public Checkout(ISaleStore store,IntentJournal journal,IErrorLog log)
        {this.store=store;this.journal=journal;this.log=log;Pending=journal.Load();}
        public SaleReceipt Confirm(IEnumerable<SaleLine> lines)
        {return Confirm(lines,null);}
        public SaleReceipt Confirm(IEnumerable<SaleLine> lines,DondeMonin.Alfa05.Cash.CashPlan payment)
        {return Confirm(lines,payment,null);}
        public SaleReceipt Confirm(IEnumerable<SaleLine> lines,DondeMonin.Alfa05.Cash.CashPlan payment,string stockLocal)
        {
            try
            {
                if(Pending==null)Pending=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,lines,payment,stockLocal);
                // Si existe pendiente se reintenta exactamente esa solicitud; no otro carrito.
                journal.Save(Pending);
                SaleReceipt receipt=store.Commit(Pending);
                if(receipt.Sale.Fingerprint!=Pending.Fingerprint||receipt.Sale.StockLocal!=Pending.StockLocal||!DondeMonin.Alfa05.Cash.CashPlan.Same(receipt.Sale.Payment,Pending.Payment))throw new InvalidOperationException("Recibo no corresponde");
                journal.Archive(Pending);
                Pending=null;
                return receipt; // Unicamente despues de COMMIT / recibo confirmado previo.
            }
            catch(Exception e){try{log.Record("confirmar",e);}catch{/* Un logger externo tampoco cambia semantica. */}throw;}
        }
    }
}
