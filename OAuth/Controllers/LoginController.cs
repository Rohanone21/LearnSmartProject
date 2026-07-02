using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using System;

[Route("api/[controller]")]
[ApiController]
public class LoginController : ControllerBase
{
    [HttpGet("login")]
    public async Task Login()
    {
        await HttpContext.ChallengeAsync(GoogleDefaults.AuthenticationScheme,
            new AuthenticationProperties
            {
                RedirectUri = Url.Action("GoogleResponse", "Login")
                // OR simply:
                // RedirectUri = "/api/login/google-response"
            });
    }

    [HttpGet("google-response")]
    public async Task<IActionResult> GoogleResponse()
    {
        var result = await HttpContext.AuthenticateAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        if (!result.Succeeded || result.Principal == null)
            return BadRequest("Authentication failed");

        var email = result.Principal.FindFirst(
            System.Security.Claims.ClaimTypes.Email)?.Value;

        var givenName = result.Principal.FindFirst(
            System.Security.Claims.ClaimTypes.GivenName)?.Value;

        var surname = result.Principal.FindFirst(
            System.Security.Claims.ClaimTypes.Surname)?.Value;

        var fullName = $"{givenName} {surname}";

        Console.WriteLine($"Name: {fullName}");

        return Redirect($"http://localhost:4200/Course?email={email}&name={fullName}");
    }

    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return Ok("Logout successful");
    }
}