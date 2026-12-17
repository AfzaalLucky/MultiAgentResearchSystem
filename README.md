# MultiAgentAI

An ASP.NET Core Web API that orchestrates a team of specialist Claude-powered agents
(Research, Planning, Developer, Data, Security, QA) behind a single Master agent.
Give it a request; it decomposes the request into a dependency-ordered plan, dispatches
each task to the right specialist, runs independent tasks in parallel, and synthesizes
the results into one answer.

Built on the official [Anthropic C# SDK](https://www.nuget.org/packages/Anthropic), using
`claude-opus-5` by default.

## How it works

```
Controllers/MultiAgentController   -> HTTP entry points
Orchestration/MasterAgent          -> decomposes a request into a plan (structured output),
                                       runs it, synthesizes the final answer
Orchestration/AgentCoordinator     -> executes a plan's tasks in dependency-ordered
                                       parallel waves
Orchestration/TaskDispatcher       -> routes one task to the specialist agent for its type
Agents/BaseAgent                   -> shared Claude tool-use loop (thinking, tool calls,
                                       result round-trip) every specialist builds on
Agents/*Agent                      -> Research, Planning, Developer, Data, Security, QA -
                                       each just a system prompt + allowed tools
Tools/ToolRegistry + IAgentTool     -> custom tools agents can call (file_read, file_write,
                                       list_files), sandboxed to Tools/FileSystemTools'
                                       WorkspaceOptions root
Memory/ConversationMemory           -> per-conversation message history
Memory/AgentMemory                  -> long-term per-agent-type notes
Models/*                            -> AgentTask, AgentResult, AgentContext, AgentOptions
```

A request flows as:

1. **`MasterAgent.BuildPlanAsync`** asks Claude (structured JSON output) to break the
   request into a small list of tasks, each assigned to one specialist agent type, with
   `dependsOn` edges where a task needs a prior task's output.
2. **`AgentCoordinator.ExecuteAsync`** runs the plan: all tasks whose dependencies are
   done execute in parallel each "wave," until the whole plan completes. Each task goes
   through **`TaskDispatcher`**, which hands it to the matching agent.
3. Each specialist agent (**`BaseAgent.RunAsync`**) runs its own Claude tool-use loop:
   call the model, execute any `tool_use` blocks via the `ToolRegistry`, feed results
   back, repeat until the model stops calling tools (or a turn limit is hit).
4. **`MasterAgent.SynthesizeAsync`** takes every task's result and asks Claude to
   integrate them into one coherent final answer.

## Specialist agents

| Agent | Purpose | Tools |
|---|---|---|
| **Research** | Investigates a topic and summarizes findings with sources | Claude's built-in web search (server-side) |
| **Planning** | Breaks a goal into an ordered plan, reasons about tradeoffs | none (pure reasoning) |
| **Developer** | Implements code/content in the shared workspace | `file_read`, `file_write`, `list_files` |
| **Data** | Inspects and reports on data files | `file_read`, `list_files` |
| **Security** | Reviews code/designs for vulnerabilities; read-only | `file_read`, `list_files` |
| **QA** | Verifies an implementation, writes test reports | `file_read`, `file_write`, `list_files` |

All custom file tools are sandboxed under the configured workspace root - a tool call
that tries to escape it (e.g. `../../secrets`) is rejected.

## Prerequisites

- .NET 9 SDK
- An Anthropic API key. The SDK reads credentials automatically in this order:
  `ANTHROPIC_API_KEY` env var -> `ANTHROPIC_AUTH_TOKEN` -> an active `ant auth login`
  profile. Easiest: `export ANTHROPIC_API_KEY=sk-ant-...` (or the Windows equivalent)
  before running.

## Running it

```bash
dotnet restore
dotnet build
dotnet run
```

By default this starts Kestrel on the URL(s) in `Properties/launchSettings.json`
(`dotnet run` prints the actual address). In development, Swagger/OpenAPI is available
at `/openapi/v1.json`.

### Configuration

`appsettings.json`:

```json
{
  "Anthropic": {
    "Model": "claude-opus-5",
    "MaxTokens": 16000,
    "MaxToolTurns": 8
  },
  "Workspace": {
    "RootPath": "workspace"
  }
}
```

- `Anthropic:Model` - model ID used by every agent and by the Master agent's planning/synthesis calls.
- `Anthropic:MaxTokens` - per-request `max_tokens`.
- `Anthropic:MaxToolTurns` - safety cap on how many tool-use round trips one agent run may take.
- `Workspace:RootPath` - directory the file tools read/write in (relative paths resolve against this; it's created automatically). Override via `appsettings.Development.json`, an environment variable (`Workspace__RootPath`), or `--Workspace:RootPath=...` on the command line.

## API

### `POST /api/multiagent/request`

The full pipeline: plan the request across specialist agents, execute the plan, return
a synthesized answer.

**Request body**

```json
{
  "userRequest": "Write a short poem about the ocean to a file called poem.txt in the workspace, then review it for any issues.",
  "conversationId": null
}
```

`conversationId` is optional - omit it to start a new conversation; pass one back in to
continue an existing conversation's memory on a follow-up request.

**Response body**

```json
{
  "conversationId": "951425337e0a4bb3ad853c8af3112b9e",
  "plan": [
    { "id": "t1", "agentType": "Developer", "objective": "...", "dependsOn": [], "status": "Completed" },
    { "id": "t2", "agentType": "QA", "objective": "...", "dependsOn": ["t1"], "status": "Completed" }
  ],
  "results": [
    { "taskId": "t1", "agentType": "Developer", "success": true, "output": "...", "inputTokens": 4457, "outputTokens": 952, "duration": "00:00:17.13" },
    { "taskId": "t2", "agentType": "QA", "success": true, "output": "...", "inputTokens": 5270, "outputTokens": 4692, "duration": "00:01:07.52" }
  ],
  "finalAnswer": "## Done - poem.txt is written and reviewed\n\n..."
}
```

**Example**

```bash
curl -s -X POST http://localhost:5062/api/multiagent/request \
  -H "Content-Type: application/json" \
  -d '{"userRequest":"Write a short poem about the ocean to a file called poem.txt in the workspace, then review it for any issues."}'
```

### `POST /api/multiagent/task`

Runs a single task against one specialist agent directly, bypassing planning. Useful for
testing an individual agent or when you already know which specialist should handle the
work.

**Request body**

```json
{
  "agentType": "Planning",
  "objective": "In one sentence, what order should we build a REST API in: auth, db schema, endpoints, tests?",
  "input": null,
  "conversationId": null
}
```

`agentType` is one of `Research`, `Planning`, `Developer`, `Data`, `Security`, `QA`.

**Example**

```bash
curl -s -X POST http://localhost:5062/api/multiagent/task \
  -H "Content-Type: application/json" \
  -d '{"agentType":"Developer","objective":"Write a file named hello.txt containing the text Hello from the multi-agent system, then list the workspace files to confirm it exists."}'
```

**Response body**

```json
{
  "taskId": "bca1f098b9a143d8a22f8881b68ce968",
  "agentType": "Developer",
  "success": true,
  "output": "Done.\n\n...",
  "error": null,
  "inputTokens": 2676,
  "outputTokens": 280,
  "duration": "00:00:05.39"
}
```

## Extending it

- **Add a tool**: implement `IAgentTool` (see `Tools/FileSystemTools.cs` for examples),
  register it with `builder.Services.AddSingleton<IAgentTool, YourTool>()` in
  `Program.cs`, then allow it in an agent's `AllowedTools` override.
- **Add a specialist agent**: subclass `BaseAgent`, set `Type`, `SystemPrompt`, and
  `AllowedTools`/`ExtraTools`, register it with
  `builder.Services.AddSingleton<BaseAgent, YourAgent>()`, and add its name to the
  `agentType` enum list in `MasterAgent`'s plan schema so the planner can assign it work.
- **Persist memory**: `ConversationMemory` and `AgentMemory` are in-process only
  (`ConcurrentDictionary`-backed). Swap their storage for a database or cache if you need
  state to survive a restart or to be shared across instances.

## Notes

- Every agent call runs with adaptive thinking and `effort: high`. Tune
  `Anthropic:MaxTokens`/model choice in config if you want cheaper/faster runs.
- `AgentCoordinator` throws if a plan's dependencies form a cycle.
- The Master agent's planning call uses Claude's structured output (`output_config.format`)
  to get a strict JSON task list back - see `Orchestration/MasterAgent.cs`'s `PlanSchema`.
