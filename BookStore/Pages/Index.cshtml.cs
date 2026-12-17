using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
namespace BookStore.Pages;
public class IndexModel(StoreContext db):PageModel{
 public record Row(int Id,string Title,string Genre,string? Isbn,List<string> Authors,int Available,bool Pdf);
 public List<Row> Rows {get;set;}=[];
 [BindProperty(SupportsGet=true)] public string? Q {get;set;}
 [BindProperty(SupportsGet=true)] public string? A {get;set;}
 [BindProperty(SupportsGet=true)] public string? G {get;set;}
 [BindProperty(SupportsGet=true)] public string? I {get;set;}
 [BindProperty(SupportsGet=true)] public int P {get;set;}=1;
 public bool More {get;set;}
 public async Task OnGetAsync(){P=Math.Clamp(P,1,1000000);var q=db.Books.AsNoTracking();
 if(!string.IsNullOrWhiteSpace(Q))q=q.Where(x=>x.Title.Contains(Q.Trim()));
 if(!string.IsNullOrWhiteSpace(A))q=q.Where(x=>x.Credits.Any(c=>c.Author.Name.Contains(A.Trim())));
 if(!string.IsNullOrWhiteSpace(G))q=q.Where(x=>x.Genre==G.Trim());
 if(!string.IsNullOrWhiteSpace(I))q=q.Where(x=>x.Isbn==I.Replace("-","").Replace(" ",""));
 Rows=await q.OrderBy(x=>x.Title).ThenBy(x=>x.Id).Skip((P-1)*20).Take(21).Select(x=>new Row(x.Id,x.Title,x.Genre,x.Isbn,x.Credits.OrderBy(c=>c.Author.Name).Select(c=>c.Author.Name).ToList(),x.Copies.Count(c=>c.State==Status.Available),x.Asset!=null)).ToListAsync();
 More=Rows.Count>20;if(More)Rows.RemoveAt(20);}
 public async Task<IActionResult> OnGetPdfAsync(int id){var file=await db.Assets.AsNoTracking().SingleOrDefaultAsync(x=>x.BookId==id);
 if(file==null)return NotFound();
 if(!CryptographicOperations.FixedTimeEquals(SHA256.HashData(file.Content),file.Digest))return StatusCode(409,"Контрольна сума не збігається");
 Response.Headers["Cache-Control"]="no-store";return File(file.Content,"application/pdf",$"book-{id}.pdf");}}
