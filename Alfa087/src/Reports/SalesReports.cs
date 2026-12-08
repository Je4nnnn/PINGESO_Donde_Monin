using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa04.Reports
{
    public sealed class ReportLine
    {
        public string Code,Description,Treatment,Evidence;
        public long Price,Quantity,Total;
        public int Rate;
    }
    public sealed class ReportSale
    {
        public Guid Id;
        public DateTime Utc;
        public DateTimeOffset Local;
        public long Total;
        internal string Fingerprint;
        public readonly List<ReportLine> Lines=new List<ReportLine>();
    }
    public sealed class ProductTotal
    {
        public string Code,Description;
        public long Price,Quantity,Total;
    }
    public sealed class VoidedSaleInfo
    {
        public Guid SaleId;
        public string VoidId, VoidedUtc, Actor, Reason, CashCompensation;
        public DateTimeOffset SaleLocal;
        public long Total, CashAmount;
        public bool RestoredStock;
    }
    public sealed class ReportResult
    {
        public DateTime Start,End;
        public DateTime GeneratedUtc;
        public string Zone;
        public int ReserveBasisPoints,ConfiguredRate;
        public long Gross,Taxable,Exempt,NonTaxable,Unknown,Tax,Net,Reserve,VoidedGross;
        public int TaxableSales,ExemptSales,UnknownSales,VoidedCount;
        public readonly List<ReportSale> Sales=new List<ReportSale>();
        public readonly List<VoidedSaleInfo> VoidedSales=new List<VoidedSaleInfo>();
        public readonly List<ProductTotal> Products=new List<ProductTotal>();
    }
    public sealed class SalesReports
    {
        readonly string path;
        public static TimeZoneInfo BusinessZone { get { return TimeZoneInfo.FindSystemTimeZoneById("Pacific SA Standard Time"); } }
        public static DateTime Today { get {return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,BusinessZone).Date;} }
        public SalesReports(string path){this.path=ProjectPaths.Inside(path);}
        public static long IncludedTax(long gross,int basisPoints)
        {
            if(gross<0||basisPoints<0||basisPoints>10000)throw new ArgumentException("Importe o tasa invalida");
            return checked((long)Decimal.Round((decimal)gross*basisPoints/(10000m+basisPoints),0,MidpointRounding.AwayFromZero));
        }
        public ReportResult Query(DateTime start,DateTime end)
        {
            start=start.Date;end=end.Date;
            if(start.Year<2000||end.Year>2099||end<start||(end-start).TotalDays>3660)throw new ArgumentException("Rango: 2000-2099, maximo 3661 dias");
            var zone=BusinessZone;
            var result=new ReportResult{Start=start,End=end,GeneratedUtc=DateTime.UtcNow,Zone=zone.Id};
            var sales=new Dictionary<Guid,ReportSale>();
            var voidMap=new Dictionary<Guid,VoidedSaleInfo>();
            var allSales=new List<ReportSale>();
            // Ventana UTC amplia + filtro local exacto: no convierte medianoches chilenas
            // inexistentes/ambiguas durante DST. Fin local inclusivo; filtro UTC semiabierto.
            string lower=DateTime.SpecifyKind(start.AddHours(-15),DateTimeKind.Utc).ToString("o",CultureInfo.InvariantCulture);
            string upper=DateTime.SpecifyKind(end.AddDays(1).AddHours(15),DateTimeKind.Utc).ToString("o",CultureInfo.InvariantCulture);
            using(Db db=new Db(path,true,false))
            {
                db.Exec("BEGIN");
                try
                {
                    int[] settings=TaxSnapshot.ReadSettings(db);result.ConfiguredRate=settings[0];result.ReserveBasisPoints=settings[1];
                    if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='sale_voids'")!=0)
                    {
                        using(Statement vr=db.Query("SELECT sale_id,id,created_utc,actor,reason,restored_stock,cash_compensation,cash_amount FROM sale_voids"))
                            while(vr.Row())
                                voidMap[Guid.Parse(vr.Text(0))]=new VoidedSaleInfo{SaleId=Guid.Parse(vr.Text(0)),VoidId=vr.Text(1),VoidedUtc=vr.Text(2),Actor=vr.Text(3),Reason=vr.Text(4),RestoredStock=vr.Long(5)==1,CashCompensation=vr.Text(6),CashAmount=vr.Long(7)};
                    }
                    using(Statement row=db.Query("SELECT s.id,s.created_utc,s.total,s.fingerprint,l.position,l.code,l.name,l.price,l.quantity,l.total,COALESCE(t.treatment,'SIN_CLASIFICAR'),COALESCE(t.rate_bp,0),COALESCE(t.evidence,'SIN_EVIDENCIA_HISTORICA') FROM sales s JOIN sale_lines l ON l.sale_id=s.id LEFT JOIN sale_tax t ON t.sale_id=l.sale_id AND t.position=l.position WHERE s.created_utc>=? AND s.created_utc<? ORDER BY s.created_utc,s.id,l.position",lower,upper))
                    {
                        int scanned=0;
                        while(row.Row())
                        {
                            if(++scanned>100000)throw new InvalidOperationException("Consulta supera 100000 lineas: reduzca rango, no se muestra un parcial");
                            DateTime utc=DateTime.Parse(row.Text(1),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind);
                            if(utc.Kind!=DateTimeKind.Utc)throw new InvalidDataException("Fecha historica no UTC");
                            DateTimeOffset local=TimeZoneInfo.ConvertTime(new DateTimeOffset(utc),zone);
                            if(local.Date<start||local.Date>end)continue;
                            Guid id=Guid.Parse(row.Text(0));ReportSale sale;
                            if(!sales.TryGetValue(id,out sale))
                            {
                                sale=new ReportSale{Id=id,Utc=utc,Local=local,Total=row.Long(2),Fingerprint=row.Text(3)};
                                sales.Add(id,sale);allSales.Add(sale);
                            }
                            if(row.Long(4)!=sale.Lines.Count)throw new InvalidDataException("Posiciones historicas inconsistentes");
                            sale.Lines.Add(new ReportLine{Code=row.Text(5),Description=row.Text(6),Price=row.Long(7),Quantity=row.Long(8),Total=row.Long(9),Treatment=row.Text(10),Rate=checked((int)row.Long(11)),Evidence=row.Text(12)});
                        }
                    }
                    db.Exec("COMMIT");
                }
                catch {try{db.Exec("ROLLBACK");}catch{} throw;}
            }
            // Agregacion fuera de la transaccion: libera lector antes del calculo y CSV.
            var productIndex=new Dictionary<Tuple<string,string,long>,ProductTotal>();
            foreach(var sale in allSales)
            {
                var original=new List<SaleLine>();var groups=new Dictionary<int,long>();bool taxable=false,exempt=false,unknown=false;
                foreach(var line in sale.Lines)
                {
                    original.Add(new SaleLine(new Product(line.Code,line.Description,line.Price),checked((int)line.Quantity)));
                    if(line.Total!=checked(line.Price*line.Quantity))throw new InvalidDataException("Importe historico inconsistente");
                }
                var verified=new SaleRequest(sale.Id,sale.Utc,original);
                if(verified.Fingerprint!=sale.Fingerprint||verified.Total!=sale.Total)throw new InvalidDataException("Snapshot historico inconsistente");
                VoidedSaleInfo voidInfo;
                if(voidMap.TryGetValue(sale.Id,out voidInfo))
                {
                    voidInfo.SaleLocal=sale.Local;voidInfo.Total=sale.Total;
                    result.VoidedSales.Add(voidInfo);result.VoidedCount++;result.VoidedGross=checked(result.VoidedGross+sale.Total);
                    continue;
                }
                result.Sales.Add(sale);
                foreach(var line in sale.Lines)
                {
                    if(line.Treatment=="AFECTA")
                    {
                        if(line.Rate<0||line.Rate>10000)throw new InvalidDataException("Tasa historica invalida");
                        taxable=true;result.Taxable=checked(result.Taxable+line.Total);
                        if(!groups.ContainsKey(line.Rate))groups.Add(line.Rate,0);
                        groups[line.Rate]=checked(groups[line.Rate]+line.Total);
                    }
                    else if(line.Treatment=="EXENTA"){exempt=true;result.Exempt=checked(result.Exempt+line.Total);}
                    else if(line.Treatment=="NO_AFECTA"){result.NonTaxable=checked(result.NonTaxable+line.Total);}
                    else if(line.Treatment=="SIN_CLASIFICAR"){unknown=true;result.Unknown=checked(result.Unknown+line.Total);}
                    else throw new InvalidDataException("Clasificacion historica invalida");
                    ProductTotal product;var key=Tuple.Create(line.Code,line.Description,line.Price);productIndex.TryGetValue(key,out product);
                    if(product==null){product=new ProductTotal{Code=line.Code,Description=line.Description,Price=line.Price};result.Products.Add(product);productIndex.Add(key,product);}
                    product.Quantity=checked(product.Quantity+line.Quantity);product.Total=checked(product.Total+line.Total);
                }
                foreach(var group in groups)result.Tax=checked(result.Tax+IncludedTax(group.Value,group.Key));
                if(taxable)result.TaxableSales++;if(exempt)result.ExemptSales++;if(unknown)result.UnknownSales++;
                result.Gross=checked(result.Gross+sale.Total);
            }
            result.Net=checked(result.Taxable-result.Tax);
            result.Reserve=checked((long)Decimal.Round((decimal)result.Tax*result.ReserveBasisPoints/10000m,0,MidpointRounding.AwayFromZero));
            if(result.Gross!=checked(result.Taxable+result.Exempt+result.NonTaxable+result.Unknown))throw new InvalidDataException("Conciliacion fallida");
            return result;
        }
        static string Field(string text)
        {
            // Previene formulas al abrir con planilla, conserva ceros/codigos como texto.
            if(text.Length>0&&(text[0]=='='||text[0]=='+'||text[0]=='-'||text[0]=='@'||Char.IsWhiteSpace(text[0])||Char.IsDigit(text[0])))text="'"+text;
            return "\""+text.Replace("\"","\"\"")+"\"";
        }
        public static void Export(ReportResult report,string destination)
        {
            destination=ProjectPaths.Inside(destination);
            if(File.Exists(destination))throw new IOException("No sobrescribir CSV anterior");
            string staging=ProjectPaths.Inside(destination+"."+Guid.NewGuid().ToString("N")+".incompleto");
            // Publica solo al finalizar; un fallo conserva .incompleto para diagnostico.
            using(var file=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(file,new UTF8Encoding(true)))
            {
                writer.WriteLine("UUID;FechaUTC;FechaChileConOffset;CodigoTexto;Descripcion;PrecioCLP;Cantidad;ImporteCLP;Tratamiento;TasaPuntosBase;Evidencia");
                foreach(var sale in report.Sales)foreach(var line in sale.Lines)
                    writer.WriteLine(Field(sale.Id.ToString("D"))+";"+Field(sale.Utc.ToString("o",CultureInfo.InvariantCulture))+";"+Field(sale.Local.ToString("o",CultureInfo.InvariantCulture))+";"+Field(line.Code)+";"+Field(line.Description)+";"+line.Price.ToString(CultureInfo.InvariantCulture)+";"+line.Quantity.ToString(CultureInfo.InvariantCulture)+";"+line.Total.ToString(CultureInfo.InvariantCulture)+";"+Field(line.Treatment)+";"+line.Rate.ToString(CultureInfo.InvariantCulture)+";"+Field(line.Evidence));
                writer.Flush();file.Flush(true);
            }
            File.Move(staging,destination);
        }
    }
}
