using AIPoweredOnlineShop.Models;
using AIPoweredOnlineShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AIPoweredOnlineShop.Controllers;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AssistantController(ShoppingAssistantService assistant) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("assistant"), RequestSizeLimit(8192)]
    public async Task<IActionResult> Ask([FromBody] AssistantRequest? input, CancellationToken cancellation)
    {
        if (input == null || !ModelState.IsValid || string.IsNullOrWhiteSpace(input.Question)
            || (input.QuickAction != null && (input.QuickAction != "compare-phones" ||
                input.Question.Trim() != "Compare two smartphones"))
            || input.Question.Contains('\0') || input.PreviousIds.Any(id => id <= 0)
            || input.PreviousIds.Distinct().Count() != input.PreviousIds.Length
            || input.History.Any(s => string.IsNullOrWhiteSpace(s) || s.Length > 500 || s.Contains('\0')))
            return BadRequest();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            return Ok(await assistant.AnswerAsync(input, deadline.Token));
        }
        catch (OperationCanceledException)
        {
            return StatusCode(504, new AssistantResponse("The search timed out. Please try again.", []));
        }
        catch (Exception)
        {
            // Never forward provider errors, request content or configuration to the browser.
            return StatusCode(503, new AssistantResponse(
                "The assistant is unavailable right now. Please browse Products or try again later.", []));
        }
    }
}
