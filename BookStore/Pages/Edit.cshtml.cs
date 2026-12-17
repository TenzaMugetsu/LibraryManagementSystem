using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
namespace BookStore.Pages;
[Authorize(Roles="Librarian,Admin")]public class EditModel(StoreContext db):PageModel{
 public class Form{
 [Required,MaxLength(240)]public string Title {get;set;}="";
 [Required,MaxLength(160)]public string Publisher {get;set;}="";
 [Required,MaxLength(80)]public string Genre {get;set;}="";
 [Range(1,9999)]public int Year {get;set;}
 [Range(1,int.MaxValue)]public int Pages {get;set;}
 [Required]public string Version {get;set;}="";
 }
 [BindProperty]public Form Input {get;set;}=new();
 public async Task<IActionResult> OnGetAsync(int id){
 var b=await db.Books.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);if(b==null)return NotFound();
 Input=new(){Title=b.Title,Publisher=b.Publisher,Genre=b.Genre,Year=b.Year,Pages=b.Pages,Version=Convert.ToBase64String(b.Version)};return Page();}
 public async Task<IActionResult> OnPostAsync(int id){
 if(!ModelState.IsValid)return Page();var b=await db.Books.FindAsync(id);if(b==null)return NotFound();
 if(Input.Version!=Convert.ToBase64String(b.Version))return StatusCode(409,"Опис змінився. Відкрийте картку знову.");
 b.Title=Input.Title.Trim();b.Publisher=Input.Publisher.Trim();b.Genre=Input.Genre.Trim();b.Year=Input.Year;b.Pages=Input.Pages;
 db.Events.Add(new(){Actor=User.FindFirstValue(ClaimTypes.NameIdentifier)!,Event=$"catalog.edit book={id}"});
 try{await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return StatusCode(409,"Конфлікт редагування. Оновіть картку.");}
 return RedirectToPage("/Edition",new{id});}}
