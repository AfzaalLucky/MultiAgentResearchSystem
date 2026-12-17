using System.Text.Json.Serialization;
using Anthropic;
using MultiAgentAI.Agents;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Orchestration;
using MultiAgentAI.Tools;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection("Anthropic"));
builder.Services.Configure<WorkspaceOptions>(builder.Configuration.GetSection("Workspace"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<WorkspaceOptions>>().Value);

// Anthropic client. Reads ANTHROPIC_API_KEY from the environment by default.
builder.Services.AddSingleton<AnthropicClient>(_ => new AnthropicClient());

// Tools available to agents.
builder.Services.AddSingleton<IAgentTool, FileReadTool>();
builder.Services.AddSingleton<IAgentTool, FileWriteTool>();
builder.Services.AddSingleton<IAgentTool, ListFilesTool>();
builder.Services.AddSingleton<ToolRegistry>();

// Shared memory.
builder.Services.AddSingleton<ConversationMemory>();
builder.Services.AddSingleton<AgentMemory>();

// Specialist agents.
builder.Services.AddSingleton<BaseAgent, ResearchAgent>();
builder.Services.AddSingleton<BaseAgent, PlanningAgent>();
builder.Services.AddSingleton<BaseAgent, DeveloperAgent>();
builder.Services.AddSingleton<BaseAgent, DataAgent>();
builder.Services.AddSingleton<BaseAgent, SecurityAgent>();
builder.Services.AddSingleton<BaseAgent, QAAgent>();

// Orchestration.
builder.Services.AddSingleton<TaskDispatcher>();
builder.Services.AddSingleton<AgentCoordinator>();
builder.Services.AddSingleton<MasterAgent>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
