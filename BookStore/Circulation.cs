using Microsoft.EntityFrameworkCore;
namespace BookStore;
public static class Circulation{
 public static async Task Move(StoreContext db,int id,byte[] version,string action,string? card,string actor){
 await using var transaction=await db.Database.BeginTransactionAsync();
 var rows=await db.Copies.FromSqlInterpolated($"SELECT * FROM `Copies` WHERE `Id`={id} FOR UPDATE").ToListAsync();
 var c=rows.SingleOrDefault()??throw new ArgumentException("Примірник відсутній");
 if(!version.SequenceEqual(c.Version))throw new ArgumentException("Картка застаріла. Оновіть список.");
 var now=DateTime.UtcNow;
 switch(action){
 case "issue" when c.State==Status.Available:
 var patron=await db.Patrons.SingleOrDefaultAsync(p=>p.Card==card)??throw new ArgumentException("Квиток не зареєстровано");
 db.Loans.Add(new(){CopyId=id,PatronId=patron.Id,IssuedUtc=now});c.State=Status.Issued;break;
 case "return" when c.State==Status.Issued:
 var loan=await db.Loans.SingleAsync(x=>x.CopyId==id&&x.ReturnedUtc==null);
 loan.ReturnedUtc=now;c.State=Status.Available;break;
 case "lose" when c.State==Status.Available:c.State=Status.Lost;break;
 case "find" when c.State==Status.Lost:c.State=Status.Available;break;
 case "retire" when c.State is Status.Available or Status.Lost:c.State=Status.Retired;break;
 default:throw new ArgumentException("Перехід для поточного стану заборонено");}
 db.Events.Add(new(){Actor=actor,Event=$"{action} copy={id}"});await db.SaveChangesAsync();
 await transaction.CommitAsync();
 }}
