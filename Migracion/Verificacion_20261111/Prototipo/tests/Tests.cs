using System;
using DondeMonin;
class Tests {
 static int count; static void Check(bool value,string name){if(!value)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);count++;}
 static void Reject(Action action,string name){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}catch(InvalidOperationException){rejected=true;}Check(rejected,name);}
 static int Main(){try{
  Register r=new Register();Product p=new Product("Demo",1190,true);DateTime day=new DateTime(2026,1,1);
  Reject(delegate{r.Sell(day);},"carrito vacio");Reject(delegate{r.Add(p,0);},"cantidad cero");Reject(delegate{r.Add(p,-1);},"cantidad negativa");Reject(delegate{r.Add(p,1000);},"cantidad sobre limite");Reject(delegate{r.Add(null,1);},"producto nulo");Reject(delegate{new Product("",1,true);},"nombre vacio");Reject(delegate{new Product("x",-1,true);},"precio negativo");Reject(delegate{new Product("x",1.5m,true);},"precio fraccionario");
  r.Add(p,2);Check(r.Total==2380&&r.Tax==380,"total y IVA contenido");r.Add(new Product("Exento",1000,false),1);Check(r.Total==3380&&r.Tax==380,"mezcla afecta y exenta");Receipt first=r.Sell(day);Check(r.Total==0&&r.Lines.Count==0,"limpieza tras venta");Check(r.DayTotal(day)==3380&&r.DayTax(day)==380&&r.DayCount(day)==1,"resumen diario");r.Add(p,1);Receipt second=r.Sell(day.AddDays(1));Check(first.Id!=second.Id,"identificadores distintos");Check(r.DayCount(day)==1&&r.DayTotal(day.AddDays(1))==1190,"separacion fechas");r.Add(new Product("Redondeo",2500,true),1);Check(r.Tax==399,"redondeo peso");r.Remove(0);Check(r.Total==0,"quitar linea");Reject(delegate{r.Remove(-1);},"seleccion invalida");r.Add(p,999);Check(r.Total==1188810,"cantidad maxima");r.Clear();Check(r.Total==0&&r.Tax==0,"vaciar");Console.WriteLine("PASS TOTAL "+count);return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
