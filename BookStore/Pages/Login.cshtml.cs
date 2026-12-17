using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace BookStore.Pages;
public class LoginModel(SignInManager<IdentityUser> sign):PageModel{
 public async Task<IActionResult> OnPostAsync(string name,string password){
 if(!string.IsNullOrWhiteSpace(name)&&password!=null&&(await sign.PasswordSignInAsync(name,password,false,true)).Succeeded)return RedirectToPage("/Index");
 TempData["Msg"]="Не вдалося увійти.";return Page();}
 public async Task<IActionResult> OnPostLogoutAsync(){await sign.SignOutAsync();return RedirectToPage("/Login");}}
