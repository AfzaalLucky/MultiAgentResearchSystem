using Microsoft.AspNetCore.Mvc;
using MultiAgentAI.Models;
using MultiAgentAI.Orchestration;

namespace MultiAgentAI.Controllers;

public record RequestDto(string UserRequest, string? ConversationId = null);

public record TaskDto(AgentType AgentType, string Objective, string? Input = null, string? ConversationId = null);

[ApiController]
[Route("api/[controller]")]
public class MultiAgentController(MasterAgent masterAgent, TaskDispatcher dispatcher) : ControllerBase
{
    /// <summary>Full pipeline: plan the request across specialist agents, run the plan, synthesize an answer.</summary>
    [HttpPost("request")]
    public async Task<ActionResult<MasterAgentResponse>> SubmitRequest([FromBody] RequestDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.UserRequest))
        {
            return BadRequest("userRequest is required.");
        }

        var response = await masterAgent.HandleRequestAsync(dto.UserRequest, dto.ConversationId, cancellationToken);
        return Ok(response);
    }

    /// <summary>Runs a single task against one specialist agent directly, bypassing planning.</summary>
    [HttpPost("task")]
    public async Task<ActionResult<AgentResult>> SubmitTask([FromBody] TaskDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Objective))
        {
            return BadRequest("objective is required.");
        }

        var conversationId = dto.ConversationId ?? Guid.NewGuid().ToString("n");
        var context = new AgentContext { ConversationId = conversationId, UserRequest = dto.Objective };
        var task = new AgentTask { AgentType = dto.AgentType, Objective = dto.Objective, Input = dto.Input };

        var result = await dispatcher.DispatchAsync(task, context, cancellationToken);
        return Ok(result);
    }
}
