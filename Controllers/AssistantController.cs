using Microsoft.AspNetCore.Mvc;
using StrideLabShop.Services;

namespace StrideLabShop.Controllers;

public class AssistantController : Controller
{
    public const int MaxMessageLength = 300;

    private readonly AiAssistantService _assistant;

    public AssistantController(AiAssistantService assistant)
    {
        _assistant = assistant;
    }

    // GET /Assistant
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // POST /Assistant/Ask - called by assistant.js, returns JSON
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(string? message)
    {
        message = message?.Trim();

        if (string.IsNullOrEmpty(message))
        {
            return BadRequest(new { error = "Please type a question first." });
        }

        if (message.Length > MaxMessageLength)
        {
            return BadRequest(new { error = $"Please keep your question under {MaxMessageLength} characters." });
        }

        return Json(await _assistant.AskAsync(message));
    }
}
