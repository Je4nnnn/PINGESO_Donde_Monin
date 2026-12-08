using System;
using System.Collections.Generic;
namespace DondeMonin {
 public sealed class Product {
  public string Name {get; private set;} public decimal Price {get; private set;} public bool Taxable {get; private set;}
  public Product(string name, decimal price, bool taxable) { if(String.IsNullOrWhiteSpace(name)||price<=0||price!=Decimal.Truncate(price)) throw new ArgumentException("Producto o precio CLP invalido"); Name=name;Price=price;Taxable=taxable; }
  public override string ToString(){return Name+" - $"+Price.ToString("N0");}
 }
 public sealed class Line { public Product Product {get;private set;} public int Quantity {get;private set;} public decimal Total {get{return Product.Price*Quantity;}} public Line(Product p,int q){if(p==null||q<1||q>999)throw new ArgumentException("Cantidad debe ser 1 a 999");Product=p;Quantity=q;} }
 public sealed class Receipt {public Guid Id {get;private set;} public DateTime Time {get;private set;} public decimal Total {get;private set;} public decimal Tax {get;private set;} public Receipt(decimal total,decimal tax,DateTime time){Id=Guid.NewGuid();Total=total;Tax=tax;Time=time;} }
 public sealed class Register {
  readonly List<Line> lines=new List<Line>(); readonly List<Receipt> receipts=new List<Receipt>();
  public IList<Line> Lines {get{return lines.AsReadOnly();}}
  public void Add(Product p,int q){lines.Add(new Line(p,q));}
  public void Remove(int index){if(index<0||index>=lines.Count)throw new ArgumentException("Seleccione una linea");lines.RemoveAt(index);}
  public void Clear(){lines.Clear();}
  public decimal Total {get{decimal v=0;foreach(Line l in lines)v+=l.Total;return v;}}
  public decimal Tax {get{decimal gross=0;foreach(Line l in lines)if(l.Product.Taxable)gross+=l.Total;return Decimal.Round(gross*19m/119m,0,MidpointRounding.AwayFromZero);}}
  public Receipt Sell(DateTime time){if(lines.Count==0)throw new InvalidOperationException("Carrito vacio");Receipt r=new Receipt(Total,Tax,time);receipts.Add(r);Clear();return r;}
  public decimal DayTotal(DateTime day){decimal n=0;foreach(Receipt r in receipts)if(r.Time.Date==day.Date)n+=r.Total;return n;}
  public decimal DayTax(DateTime day){decimal n=0;foreach(Receipt r in receipts)if(r.Time.Date==day.Date)n+=r.Tax;return n;}
  public int DayCount(DateTime day){int n=0;foreach(Receipt r in receipts)if(r.Time.Date==day.Date)n++;return n;}
 }
}
