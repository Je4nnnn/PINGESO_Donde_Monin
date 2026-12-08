using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DondeMonin.Alfa01.Domain
{
    public sealed class Product
    {
        public string Code { get; private set; }
        public string Name { get; private set; }
        public long Price { get; private set; }
        public Product(string code, string name, long price)
        {
            if(String.IsNullOrWhiteSpace(code)||code.Length>40||String.IsNullOrWhiteSpace(name)||name.Length>120||code.IndexOf('\0')>=0||name.IndexOf('\0')>=0||price<1||price>1000000000L)
                throw new ArgumentException("Codigo, nombre o precio ficticio fuera de limites");
            Code=code;Name=name;Price=price;
        }
        public override string ToString() { return Code+" - "+Name+" $"+Price.ToString("N0"); }
    }
    public sealed class SaleLine
    {
        public Product Product { get; private set; }
        public int Quantity { get; private set; }
        public long Total { get { return checked(Product.Price*Quantity); } }
        public SaleLine(Product product, int quantity)
        {
            if(product==null||quantity<1||quantity>999)throw new ArgumentException("Cantidad debe ser 1 a 999");
            Product=product;Quantity=quantity;
        }
    }
    public sealed class SaleRequest
    {
        readonly IList<SaleLine> lines;
        public Guid Id { get; private set; }
        public DateTime CreatedUtc { get; private set; }
        public IList<SaleLine> Lines { get { return lines; } }
        public long Total { get; private set; }
        public string Fingerprint { get; private set; }
        public DondeMonin.Alfa05.Cash.CashPlan Payment {get;private set;}
        public string StockLocal {get;private set;}
        public SaleRequest(Guid id,DateTime utc,IEnumerable<SaleLine> input,DondeMonin.Alfa05.Cash.CashPlan payment,string stockLocal):this(id,utc,input,payment)
        {if(stockLocal!=null)DondeMonin.Alfa06.Inventory.StockIdentity.Validate(stockLocal);StockLocal=stockLocal;}
        public SaleRequest(Guid id,DateTime utc,IEnumerable<SaleLine> input,DondeMonin.Alfa05.Cash.CashPlan payment):this(id,utc,input)
        {if(payment!=null)payment.Validate(Total);Payment=payment;}
        public SaleRequest(Guid id, DateTime utc, IEnumerable<SaleLine> input)
        {
            if(id==Guid.Empty||utc.Kind!=DateTimeKind.Utc||input==null)throw new ArgumentException("Identidad o fecha UTC invalida");
            List<SaleLine> snapshot=new List<SaleLine>();long total=0;
            foreach(SaleLine line in input)
            {
                if(line==null||snapshot.Count>=100)throw new ArgumentException("Maximo 100 lineas no nulas");
                snapshot.Add(line);total=checked(total+line.Total);
                if(total>1000000000000L)throw new ArgumentException("Total supera limite de laboratorio");
            }
            if(snapshot.Count==0)throw new ArgumentException("Carrito vacio");
            Id=id;CreatedUtc=utc;lines=snapshot.AsReadOnly();Total=total;Fingerprint=CalculateFingerprint();
        }
        string CalculateFingerprint()
        {
            // Canonico binario: campos UTF8 con longitud, sin delimitadores ambiguos ni cultura.
            using(MemoryStream bytes=new MemoryStream())
            {
                using(BinaryWriter writer=new BinaryWriter(bytes,Encoding.UTF8))
                {
                    writer.Write(1);writer.Write(Id.ToString("D"));writer.Write(CreatedUtc.ToString("o",CultureInfo.InvariantCulture));
                    writer.Write(lines.Count);
                    foreach(SaleLine line in lines){writer.Write(line.Product.Code);writer.Write(line.Product.Name);writer.Write(line.Product.Price);writer.Write(line.Quantity);}
                    writer.Flush();
                    using(SHA256 hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes.ToArray())).Replace("-","");
                }
            }
        }
    }
    public sealed class SaleReceipt
    {
        public SaleRequest Sale { get; private set; }
        public bool WasAlreadyStored { get; private set; }
        public SaleReceipt(SaleRequest sale,bool alreadyStored){if(sale==null)throw new ArgumentNullException("sale");Sale=sale;WasAlreadyStored=alreadyStored;}
    }
    public interface ISaleStore
    {
        SaleReceipt Commit(SaleRequest request);
        SaleRequest Find(Guid id);
        IList<Product> Catalog();
        IList<SaleRequest> Recent(int limit);
    }
}
