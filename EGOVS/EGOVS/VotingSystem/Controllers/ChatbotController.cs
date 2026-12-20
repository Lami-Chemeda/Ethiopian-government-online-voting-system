using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VotingSystem.Data;

namespace VotingSystem.Controllers;

[ApiController]
[Route("api/chatbot")]
public sealed class ChatbotController : ControllerBase
{
    private readonly AppDbContext _context;

    public ChatbotController(AppDbContext context) => _context = context;

    [HttpPost("ask")]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Ask([FromBody] ChatRequest? request)
    {
        var question = request?.Message?.Trim();
        if (string.IsNullOrWhiteSpace(question))
            return BadRequest(new { answer = "Please type a question so I can help." });
        if (question.Length > 500)
            return BadRequest(new { answer = "Please keep your question under 500 characters." });

        var text = question.ToLowerInvariant();
        if (Has(text, "who developed", "developed by", "developer", "what is egovs", "what does egovs mean", "about egovs", "about this system", "what is this system", "what does this system mean", "purpose of egovs", "why use egovs", "why was egovs", "how does egovs work", "how this system works"))
            return Ok(new { answer = "EGOVS means Ethiopian Government Online Voting System. It is a web based system designed to help eligible voters and election staff use online tools for voter registration, identity checks, election administration, voting, and published results. It aims to make the voting process easier to access, including visual login support for voters who need it. In general, a voter registers, signs in, checks the election and candidate information, casts one vote while voting is open, and can view results after they are published. Election staff manage accounts, candidates, and the election schedule. EGOVS was developed by Lami Chemeda. For official election instructions, follow announcements from the responsible election authority." });
        if (Has(text, "visual", "illiterate", "symbols", "image password"))
            return Ok(new { answer = "Visual Login is for voters whose account is configured for visual login. Open Visual Login, scan or provide the requested National ID information, then select the four symbols you chose when setting up the image password. If it fails, use Forgot Password or contact support." });
        if (Has(text, "election", "voting time", "when can i vote", "when is voting", "when is the vote", "when is election", "when does voting", "when will voting", "voting start", "voting end", "vote open", "vote active", "schedule"))
            return Ok(new { answer = await GetElectionStatusAsync() });

        var answer = Has(text, "register", "registration", "sign up", "create account")
            ? "To register, choose Register on the login page and complete the form with your National ID and required details. Follow any instructions shown after you submit the form. Open the login page to begin."
            : Has(text, "candidate", "who is running", "candidates")
                ? "Sign in as a voter and open See Candidates to view the candidate information currently listed in EGOVS."
                : Has(text, "result", "results", "winner", "votes")
                    ? "Published election results are available from the voter area under View Results. If results are not shown yet, the election supervisor may not have published them. I can’t predict or invent results."
                    : Has(text, "vote", "cast", "choose")
                        ? "Sign in as a voter, open Cast Vote, review the active candidates, and submit your choice while the election is open. The system prevents a second vote from the same voter account. Keep your choice private."
                        : Has(text, "forgot", "reset", "password", "can't login", "cannot login", "login", "sign in")
                ? "Use your National ID and password on the login page. If you forgot your password, choose Forgot Password and provide the requested identity details. Never send your password or full National ID in this chat. Voters set up for visual login should use the Visual Login option."
                        : Has(text, "contact", "help", "support", "problem", "error", "complaint")
                            ? "For account-specific help, use the Contact page or the comments/support option after signing in. Please don’t include your password or full National ID in a message."
                            : "I can help with registration, login and password recovery, visual login, voting, candidates, election timing, results, and support. Which topic do you need?";

        return Ok(new { answer });
    }

    private async Task<string> GetElectionStatusAsync()
    {
        var setting = await _context.ElectionSettings
            .OrderByDescending(e => e.Id)
            .FirstOrDefaultAsync();
        if (setting == null || !setting.IsActive)
            return "The election is not currently active. Please check the official announcement or contact an administrator for the schedule.";

        var now = DateTime.Now;
        if (now < setting.StartDate)
            return $"Voting is scheduled to start on {setting.StartDate:yyyy-MM-dd HH:mm} (system local time).";
        if (now > setting.EndDate)
            return $"The scheduled voting period ended on {setting.EndDate:yyyy-MM-dd HH:mm} (system local time).";
        return $"Voting is currently open until {setting.EndDate:yyyy-MM-dd HH:mm} (system local time). Sign in as a voter to cast your vote.";
    }

    private static bool Has(string text, params string[] terms) => terms.Any(term => text.Contains(term));

    public sealed class ChatRequest
    {
        public string? Message { get; set; }
    }
}
