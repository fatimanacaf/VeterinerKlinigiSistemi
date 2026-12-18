using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    public class JsonRpcRequest
    {
        public string Jsonrpc { get; set; } = "2.0";
        public object? Id { get; set; }
        public string Method { get; set; } = string.Empty;
        public JsonElement? Params { get; set; }
    }

    [ApiController]
    [Route("mcp")]
    [Authorize]
    public class McpController : ControllerBase
    {
        private readonly VetMcpToolService _tools;
        private readonly UserManager<ApplicationUser> _userManager;

        public McpController(VetMcpToolService tools, UserManager<ApplicationUser> userManager)
        {
            _tools = tools;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult GetManifest()
        {
            return Ok(new
            {
                protocol = "Model Context Protocol (MCP)",
                protocolVersion = "2024-11-05",
                transport = "HTTP JSON-RPC 2.0",
                endpoint = "/mcp",
                authenticatedUser = User.Identity?.Name,
                serverInfo = new { name = "VetKlinik-MCP-Server", version = "1.1.0" },
                tools = _tools.GetToolDefinitions()
            });
        }

        [HttpPost]
        public async Task<IActionResult> HandleRpc([FromBody] JsonRpcRequest? request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Method))
            {
                return BadRequest(new
                {
                    jsonrpc = "2.0",
                    id = (object?)null,
                    error = new { code = -32600, message = "Geçersiz JSON-RPC 2.0 isteği." }
                });
            }

            switch (request.Method)
            {
                case "initialize":
                    return Ok(new
                    {
                        jsonrpc = "2.0",
                        id = request.Id,
                        result = new
                        {
                            protocolVersion = "2024-11-05",
                            capabilities = new { tools = new { listChanged = false } },
                            serverInfo = new { name = "VetKlinik-MCP-Server", version = "1.1.0" }
                        }
                    });

                case "ping":
                    return Ok(new { jsonrpc = "2.0", id = request.Id, result = new { } });

                case "tools/list":
                    return Ok(new
                    {
                        jsonrpc = "2.0",
                        id = request.Id,
                        result = new { tools = _tools.GetToolDefinitions() }
                    });

                case "tools/call":
                {
                    if (!request.Params.HasValue || request.Params.Value.ValueKind != JsonValueKind.Object ||
                        !request.Params.Value.TryGetProperty("name", out var nameProp))
                    {
                        return Ok(new
                        {
                            jsonrpc = "2.0",
                            id = request.Id,
                            error = new { code = -32602, message = "tools/call için 'name' parametresi zorunludur." }
                        });
                    }

                    var toolName = nameProp.GetString() ?? string.Empty;
                    JsonElement? args = null;
                    if (request.Params.Value.TryGetProperty("arguments", out var argsProp))
                        args = argsProp;

                    var userId = _userManager.GetUserId(User);
                    var isStaff = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veteriner);

                    var exec = await _tools.ExecuteToolAsync(toolName, args, userId, isStaff);
                    var serialized = JsonSerializer.Serialize(exec.Data, new JsonSerializerOptions { WriteIndented = true });

                    return Ok(new
                    {
                        jsonrpc = "2.0",
                        id = request.Id,
                        result = new
                        {
                            isError = exec.IsError,
                            summary = exec.Summary,
                            content = new[]
                            {
                                new { type = "text", text = serialized }
                            }
                        }
                    });
                }

                default:
                    return Ok(new
                    {
                        jsonrpc = "2.0",
                        id = request.Id,
                        error = new { code = -32601, message = $"Metot bulunamadı: {request.Method}" }
                    });
            }
        }
    }
}
