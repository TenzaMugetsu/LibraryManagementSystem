using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookStore.Pages;
public class EditionModel(StoreContext db):PageModel{
 public Book Item {get;set;}=null!;
 public Dictionary<Status,int> Counts {get;set;}=[];
 public bool Pdf {get;set;}
 public async Task<IActionResult> OnGetAsync(int id){
 var item=await db.Books.AsNoTracking().Include(b=>b.Credits).ThenInclude(c=>c.Author).SingleOrDefaultAsync(x=>x.Id==id);
 if(item==null)return NotFound();Item=item;
 Counts=await db.Copies.Where(c=>c.BookId==id).GroupBy(c=>c.State).Select(g=>new {State=g.Key,N=g.Count()}).ToDictionaryAsync(x=>x.State,x=>x.N);
 Pdf=await db.Assets.AnyAsync(a=>a.BookId==id);return Page();}}
