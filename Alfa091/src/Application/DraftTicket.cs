using System;
using System.Collections.Generic;
using DondeMonin.Alfa01.Domain;

namespace DondeMonin.Alfa02.Application
{
    // Borrador en memoria. Toda regla y total se delegan al dominio ya auditado.
    public sealed class DraftTicket
    {
        static readonly Guid PreviewId = new Guid("00000000-0000-0000-0000-000000000001");
        static readonly DateTime PreviewUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        IList<SaleLine> lines = new List<SaleLine>().AsReadOnly();
        public IList<SaleLine> Lines { get { return lines; } }
        public long Total { get; private set; }

        void Replace(List<SaleLine> candidate)
        {
            // Identidad fija solo para validacion en memoria; nunca se confirma este preview.
            SaleRequest preview = candidate.Count == 0 ? null : new SaleRequest(PreviewId, PreviewUtc, candidate);
            lines = candidate.AsReadOnly();
            Total = preview == null ? 0 : preview.Total;
        }
        public void Load(IEnumerable<SaleLine> snapshot) { Replace(new List<SaleLine>(snapshot)); }
        public void Add(Product product, int quantity)
        {
            var candidate = new List<SaleLine>(lines);
            candidate.Add(new SaleLine(product, quantity));
            Replace(candidate);
        }
        public void ChangeQuantity(int index, int quantity)
        {
            var candidate = new List<SaleLine>(lines);
            candidate[index] = new SaleLine(candidate[index].Product, quantity);
            Replace(candidate);
        }
        public void Remove(int index) { var candidate = new List<SaleLine>(lines); candidate.RemoveAt(index); Replace(candidate); }
        public void Clear() { Replace(new List<SaleLine>()); }
    }
}
