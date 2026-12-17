using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Security.Cryptography;
namespace BookStore;

static class Demo {
 record Entry(string Author,string Title,byte[]? Pdf);
 public static async Task Initialize(StoreContext db,UserManager<IdentityUser> users,string password,string folder){
  const string marker="demo.v1";
  if(await db.Events.AnyAsync(x=>x.Event==marker))return;
  await using var tx=await db.Database.BeginTransactionAsync();
  if(!await db.Events.AnyAsync(x=>x.Event=="demo.catalog")){
   if(await db.Books.AnyAsync() || await db.Patrons.AnyAsync() || await db.Authors.AnyAsync())
    throw new InvalidOperationException("Demo requires an empty catalog. Remove DemoPassword to use your existing data.");
   var entries=JsonSerializer.Deserialize<Entry[]>(await File.ReadAllTextAsync(Path.Combine(folder,"Demo.json")))!;
   var authors=new Dictionary<string,Author>();
   var cards=Enumerable.Range(1,15).Select(i=>new Patron{Card=$"K-{i:000}"}).ToArray();
   db.Patrons.AddRange(cards);
   int n=0;
   foreach(var e in entries){
    if(!authors.TryGetValue(e.Author,out var author))authors[e.Author]=author=new Author{Name=e.Author};
    var b=new Book{Title=e.Title,Publisher="Навчальна серія (демо)",Year=2026,Genre="Художня література",Pages=80+4*n,Credits=[new(){Author=author}]};
    if(e.Pdf!=null)b.Asset=new(){Content=e.Pdf,Digest=SHA256.HashData(e.Pdf)};
    for(int j=0;j<2;j++){
     n++;
     var c=new Copy{Inventory=$"INV-{n:000}",State=n switch{<=5=>Status.Issued,6=>Status.Lost,7=>Status.Retired,_=>Status.Available}};
     b.Copies.Add(c);
     if(n<=20){
      var start=DateTime.UtcNow.AddDays(n-30);
      db.Loans.Add(new(){Copy=c,Patron=cards[(n-1)%15],IssuedUtc=start,ReturnedUtc=n<=5?null:start.AddDays(4)});
     }
    }
    db.Books.Add(b);
   }
   db.Events.Add(new(){Actor="demo",Event="demo.catalog"});
   await db.SaveChangesAsync();
  }
  static void Check(IdentityResult r){if(!r.Succeeded)throw new InvalidOperationException(string.Join(", ",r.Errors.Select(x=>x.Code)));}
  foreach(var role in new[]{"Reader","Librarian"})
   for(int i=1;i<=(role=="Reader"?15:2);i++){
    var u=new IdentityUser($"{role.ToLowerInvariant()}{i:00}");
    Check(await users.CreateAsync(u,password));Check(await users.AddToRoleAsync(u,role));
   }
  db.Events.Add(new(){Actor="demo",Event=marker});await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
