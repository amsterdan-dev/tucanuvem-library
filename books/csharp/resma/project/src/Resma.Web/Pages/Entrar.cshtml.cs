using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class EntrarModel(SignInManager<Usuario> login, IWebHostEnvironment ambiente) : PageModel
{
    public string Aviso => ambiente.IsDevelopment() ? "Bancada local. Use o nome de estudo." : "";
    public async Task<IActionResult> OnPostAsync(string nome, string? senha)
    {
        if (string.IsNullOrWhiteSpace(nome)) return BadRequest();
        if (ambiente.IsDevelopment())
        {
            var u = await login.UserManager.FindByNameAsync(nome);
            if (u == null) return Unauthorized();
            await login.SignInAsync(u, false);
        }
        else if (!(await login.PasswordSignInAsync(nome, senha ?? "", false, true)).Succeeded)
            return Unauthorized();
        return Redirect("/mesa");
    }
}
