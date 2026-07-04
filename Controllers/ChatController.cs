using AspNetCoreAIMemory.Models;
using AspNetCoreAIMemory.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspNetCoreAIMemory.Controllers;

[ApiController]
[Route("api")]
public class ChatController : ControllerBase
{
    private readonly MemoryOrchestrator _orchestrator;
    private readonly MemoryService _memory;
    private readonly MemoryMetricsService _metrics;

    public ChatController(MemoryOrchestrator orchestrator, MemoryService memory, MemoryMetricsService metrics)
    {
        _orchestrator = orchestrator;
        _memory = memory;
        _metrics = metrics;
    }

    [HttpPost("chat")]
    public async Task<ActionResult<ChatResponse>> Chat([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest("UserId is required");
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest("Message is required");

        if (string.IsNullOrWhiteSpace(request.ConversationId))
            request.ConversationId = Guid.NewGuid().ToString();

        var response = await _orchestrator.ProcessMessageAsync(request);
        return Ok(response);
    }

    [HttpGet("memory/{userId}")]
    public async Task<ActionResult<List<MemoryRecord>>> GetMemories(
        string userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var memories = await _memory.GetUserMemoriesAsync(userId, page, pageSize);
        return Ok(memories);
    }

    [HttpDelete("memory/{userId}")]
    public async Task<ActionResult> DeleteAllMemories(string userId)
    {
        await _memory.DeleteAllUserMemoriesAsync(userId);
        return NoContent();
    }

    [HttpDelete("memory/item/{memoryId:guid}")]
    public async Task<ActionResult> DeleteMemory(Guid memoryId)
    {
        var deleted = await _memory.DeleteMemoryAsync(memoryId);
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpGet("metrics")]
    public ActionResult<MetricsSnapshot> GetMetrics()
    {
        return Ok(_metrics.GetSnapshot());
    }
}