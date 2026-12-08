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
        {
            try
            {
                if(Pending==null)Pending=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,lines);
                // Si existe pendiente se reintenta exactamente esa solicitud; no otro carrito.
                journal.Save(Pending);
                SaleReceipt receipt=store.Commit(Pending);
                if(receipt.Sale.Fingerprint!=Pending.Fingerprint)throw new InvalidOperationException("Recibo no corresponde");
                journal.Archive(Pending);
                Pending=null;
                return receipt; // Unicamente despues de COMMIT / recibo confirmado previo.
            }
            catch(Exception e){try{log.Record("confirmar",e);}catch{/* Un logger externo tampoco cambia semantica. */}throw;}
        }
    }
}
