using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
namespace BookStore.Pages;
[Authorize(Roles="Librarian,Admin")]
[RequestSizeLimit(9*1024*1024)]
public class DeskModel(StoreContext db):PageModel{
 public List<Copy> Copies {get;set;}=[];public List<Loan> Loans {get;set;}=[];
 public async Task OnGetAsync(string? inventory){var q=db.Copies.Include(c=>c.Book).AsNoTracking();if(!string.IsNullOrWhiteSpace(inventory))q=q.Where(x=>x.Inventory==inventory.Trim());
 Copies=await q.OrderByDescending(x=>x.Id).Take(60).ToListAsync();
 var l=db.Loans.Include(x=>x.Patron).Include(x=>x.Copy).AsNoTracking();if(!string.IsNullOrWhiteSpace(inventory))l=l.Where(x=>x.Copy.Inventory==inventory.Trim());
 Loans=await l.OrderByDescending(x=>x.Id).Take(30).ToListAsync();}
 string Actor=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
 static string Text(string? s,int n){s=s?.Trim();if(string.IsNullOrEmpty(s)||s.Length>n)throw new ArgumentException("Перевірте заповнення та довжину полів");return s;}
 void Log(string s)=>db.Events.Add(new(){Actor=Actor,Event=s});
 async Task<IActionResult> Run(Func<Task> fn){try{await fn();TempData["Msg"]="Зміни збережено.";}
 catch(DbUpdateConcurrencyException){TempData["Msg"]="Запис уже змінено. Перевірте актуальний стан.";}
 catch(DbUpdateException){TempData["Msg"]="Зміни не збережено. Перевірте унікальність та посилання.";}
 catch(ArgumentException e){TempData["Msg"]=e.Message;} return RedirectToPage();}
 public Task<IActionResult> OnPostBookAsync(string title,string authors,string genre,string publisher,int year,int pages,string? isbn)=>Run(async()=>{
 var names=Text(authors,600).Split(';',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
 if(names.Count==0||names.Any(x=>x.Length>160)||year<1||year>9999||pages<=0)throw new ArgumentException("Перевірте авторів, рік і обсяг");
 isbn=isbn?.Replace("-","").Replace(" ","");if(!string.IsNullOrEmpty(isbn)&&(isbn.Length!=10&&isbn.Length!=13||isbn.Any(c=>!"0123456789X".Contains(c))))throw new ArgumentException("Перевірте формат ISBN");
 var b=new Book{Title=Text(title,240),Genre=Text(genre,80),Publisher=Text(publisher,160),Year=year,Pages=pages,Isbn=string.IsNullOrEmpty(isbn)?null:isbn};
 foreach(var name in names){var a=await db.Authors.OrderBy(x=>x.Id).FirstOrDefaultAsync(x=>x.Name==name)??new Author{Name=name};b.Credits.Add(new(){Author=a});}
 db.Books.Add(b);Log("catalog.add "+b.Title);await db.SaveChangesAsync();});
 public Task<IActionResult> OnPostCopyAsync(int bookId,string inventory)=>Run(async()=>{db.Copies.Add(new(){BookId=bookId,Inventory=Text(inventory,48)});Log("copy.add "+inventory.Trim());await db.SaveChangesAsync();});
 public Task<IActionResult> OnPostPatronAsync(string card)=>Run(async()=>{db.Patrons.Add(new(){Card=Text(card,48)});Log("patron.add");await db.SaveChangesAsync();});
 public Task<IActionResult> OnPostMoveAsync(int id,string version,string action,string? card)=>Run(async()=>{byte[] v;try{v=Convert.FromBase64String(version??"");}catch(FormatException){throw new ArgumentException("Некоректна версія");}await Circulation.Move(db,id,v,action,card?.Trim(),Actor);});
 public Task<IActionResult> OnPostPdfAsync(int bookId,IFormFile? file)=>Run(async()=>{if(file==null||file.Length<5||file.Length>8*1024*1024)throw new ArgumentException("Допустимий PDF до 8 МіБ");
 using var ms=new MemoryStream();await file.CopyToAsync(ms);var bytes=ms.ToArray();if(!bytes.AsSpan().StartsWith("%PDF-"u8))throw new ArgumentException("Заголовок PDF відсутній");
 db.Assets.Add(new(){BookId=bookId,Content=bytes,Digest=SHA256.HashData(bytes)});Log($"pdf.add book={bookId}");await db.SaveChangesAsync();});
}
