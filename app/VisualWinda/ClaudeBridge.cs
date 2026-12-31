using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;

namespace VisualWinda;

public sealed class ClaudeBridge
{
	public const string PipeName = "VisualWinda.Claude.v1";

	private readonly HashSet<string> _workingSessions = new HashSet<string>();

	public static bool Enabled = false;

	private static readonly string[] Events = new string[4] { "UserPromptSubmit", "Stop", "Notification", "PermissionRequest" };

	public bool Working { get; private set; }

	public string Project { get; private set; }

	private static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "settings.json");

	private static string HookCommand => "\"" + Environment.ProcessPath + "\" --claude-hook";

	public event Action Changed;

	public event Action<ClaudeRequest> PermissionAsked;

	public ClaudeBridge()
	{
		if (Enabled)
		{
			for (int i = 0; i < 4; i++)
			{
				Task.Run((Func<Task?>)ServeLoop);
			}
		}
	}

	private async Task ServeLoop()
	{
		while (true)
		{
			try
			{
				PipeSecurity pipeSecurity = new PipeSecurity();
				pipeSecurity.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
				using (NamedPipeServerStream server = NamedPipeServerStreamAcl.Create("VisualWinda.Claude.v1", PipeDirection.InOut, -1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, pipeSecurity))
				{
					await server.WaitForConnectionAsync();
					StreamReader streamReader = new StreamReader(server, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
					StreamWriter writer = new StreamWriter(server, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
					{
						AutoFlush = true
					};
					string text = await streamReader.ReadLineAsync();
					if (string.IsNullOrEmpty(text))
					{
						goto end_IL_00d6;
					}
					await writer.WriteLineAsync((await Handle(text)) ?? "");
					try
					{
						server.WaitForPipeDrain();
					}
					catch
					{
					}
					goto end_IL_0025;
					end_IL_00d6:;
				}
				end_IL_0025:;
			}
			catch (Exception ex)
			{
				Log.Write("claude pipe: " + ex.Message);
				await Task.Delay(500);
			}
		}
	}

	private async Task<string> Handle(string json)
	{
		JsonNode jsonNode;
		try
		{
			jsonNode = JsonNode.Parse(json);
		}
		catch
		{
			return null;
		}
		string text = ((string?)jsonNode?["hook_event_name"]) ?? "";
		string session = ((string?)jsonNode?["session_id"]) ?? "";
		string text2 = ((string?)jsonNode?["cwd"]) ?? "";
		string project = (string.IsNullOrEmpty(text2) ? "" : Path.GetFileName(text2.TrimEnd('\\', '/')));
		switch (text)
		{
		case "UserPromptSubmit":
			Ui(delegate
			{
				_workingSessions.Add(session);
				Working = true;
				Project = project;
				this.Changed?.Invoke();
			});
			return null;
		case "Stop":
			Ui(delegate
			{
				_workingSessions.Remove(session);
				Working = _workingSessions.Count > 0;
				this.Changed?.Invoke();
				Hub.Island.ShowActivity(null, "#D97757", "Claude Code закончил", string.IsNullOrEmpty(project) ? "Можно смотреть результат" : (project + " · можно смотреть результат"), null, 4.0, force: false, null, eyes: false, null, round: false, claude: true);
			});
			return null;
		case "Notification":
		{
			string msg = ((string?)jsonNode?["message"]) ?? "";
			if (msg.Contains("permission", StringComparison.OrdinalIgnoreCase) || msg.Contains("разреш", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			Ui(delegate
			{
				Hub.Island.ShowActivity(null, "#D97757", "Claude Code", Translate(msg), null, 5.0, force: false, null, eyes: false, null, round: false, claude: true);
			});
			return null;
		}
		case "PermissionRequest":
		{
			string text3 = ((string?)jsonNode?["tool_name"]) ?? "инструмент";
			ClaudeRequest req = new ClaudeRequest
			{
				Tool = text3,
				Project = project,
				SessionId = session,
				Details = Describe(text3, jsonNode?["tool_input"])
			};
			if (text3 == "AskUserQuestion")
			{
				req.Questions = ParseQuestions(jsonNode?["tool_input"]);
			}
			Ui(delegate
			{
				this.PermissionAsked?.Invoke(req);
			});
			string obj2 = ((await Task.WhenAny(req.Answer.Task, Task.Delay(TimeSpan.FromSeconds(110L))) == req.Answer.Task) ? req.Answer.Task.Result : "ask");
			if (obj2 == "ask")
			{
				Ui(delegate
				{
					Hub.Island.ClaudeRequestTimedOut(req);
				});
			}
			return obj2;
		}
		default:
			return null;
		}
	}

	private static List<ClaudeQuestion> ParseQuestions(JsonNode input)
	{
		try
		{
			List<ClaudeQuestion> list = new List<ClaudeQuestion>();
			if (!(input?["questions"] is JsonArray jsonArray))
			{
				return null;
			}
			bool value = default(bool);
			foreach (JsonNode item in jsonArray)
			{
				ClaudeQuestion claudeQuestion = new ClaudeQuestion
				{
					Text = (((string?)item?["question"]) ?? ""),
					Header = (((string?)item?["header"]) ?? ""),
					Multi = (item?["multiSelect"] is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out value) && value)
				};
				if (item?["options"] is JsonArray jsonArray2)
				{
					foreach (JsonNode item2 in jsonArray2)
					{
						claudeQuestion.Options.Add((((string?)item2?["label"]) ?? "", ((string?)item2?["description"]) ?? ""));
					}
				}
				if (claudeQuestion.Text.Length > 0 && claudeQuestion.Options.Count > 0)
				{
					list.Add(claudeQuestion);
				}
			}
			return (list.Count > 0) ? list : null;
		}
		catch
		{
			return null;
		}
	}

	private static string Translate(string msg)
	{
		if (msg.Contains("waiting for your input", StringComparison.OrdinalIgnoreCase))
		{
			return "Ждёт вашего ответа";
		}
		if (msg.Length <= 80)
		{
			return msg;
		}
		return msg.Substring(0, 80) + "…";
	}

	private static string Describe(string tool, JsonNode input)
	{
		try
		{
			if (input == null)
			{
				return "";
			}
			string text;
			switch (tool)
			{
			case "Bash":
			case "PowerShell":
				text = S("command");
				break;
			case "Edit":
			case "Read":
			case "MultiEdit":
			case "Write":
			case "NotebookEdit":
				text = S("file_path") ?? S("notebook_path");
				break;
			case "WebFetch":
				text = S("url");
				break;
			case "WebSearch":
				text = S("query");
				break;
			default:
				text = null;
				break;
			}
			string text2 = text;
			if (string.IsNullOrEmpty(text2))
			{
				text2 = input.ToJsonString(new JsonSerializerOptions
				{
					Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
				});
			}
			return (text2.Length > 400) ? (text2.Substring(0, 400) + "…") : text2;
		}
		catch
		{
			return "";
		}
		string S(string k)
		{
			return (string?)input[k];
		}
	}

	private static void Ui(Action a)
	{
		Application.Current?.Dispatcher.InvokeAsync(a);
	}

	public static int RunHook()
	{
		try
		{
			string json;
			using (StreamReader streamReader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
			{
				json = streamReader.ReadToEnd();
			}
			JsonNode jsonNode = JsonNode.Parse(json);
			string text = ((string?)jsonNode?["hook_event_name"]) ?? "";
			using NamedPipeClientStream namedPipeClientStream = new NamedPipeClientStream(".", "VisualWinda.Claude.v1", PipeDirection.InOut);
			try
			{
				namedPipeClientStream.Connect(800);
			}
			catch (Exception ex)
			{
				Log.Write("hook connect: " + ex.Message);
				return 0;
			}
			StreamWriter streamWriter = new StreamWriter(namedPipeClientStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
			{
				AutoFlush = true
			};
			StreamReader streamReader2 = new StreamReader(namedPipeClientStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			streamWriter.WriteLine(jsonNode.ToJsonString());
			string text2 = streamReader2.ReadLine() ?? "";
			if (text == "PermissionRequest" && text2.StartsWith("answers:"))
			{
				JsonObject jsonObject = (jsonNode?["tool_input"]?.DeepClone() as JsonObject) ?? new JsonObject();
				jsonObject["answers"] = JsonNode.Parse(text2.Substring(8));
				JsonObject jsonObject2 = new JsonObject { ["hookSpecificOutput"] = new JsonObject
				{
					["hookEventName"] = "PermissionRequest",
					["decision"] = new JsonObject
					{
						["behavior"] = "allow",
						["updatedInput"] = jsonObject
					}
				} };
				using StreamWriter streamWriter2 = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				streamWriter2.Write(jsonObject2.ToJsonString());
			}
			else if (text == "PermissionRequest" && (text2 == "allow" || text2 == "deny"))
			{
				JsonObject jsonObject3 = new JsonObject { ["behavior"] = text2 };
				if (text2 == "deny")
				{
					jsonObject3["message"] = "Отклонено на острове Visual Winda";
				}
				JsonObject jsonObject4 = new JsonObject { ["hookSpecificOutput"] = new JsonObject
				{
					["hookEventName"] = "PermissionRequest",
					["decision"] = jsonObject3
				} };
				using StreamWriter streamWriter3 = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				streamWriter3.Write(jsonObject4.ToJsonString());
			}
		}
		catch (Exception ex2)
		{
			Log.Write("hook: " + ex2.Message);
		}
		return 0;
	}

	public static bool IsInstalled()
	{
		try
		{
			if (!File.Exists(SettingsPath))
			{
				return false;
			}
			return File.ReadAllText(SettingsPath).Contains("--claude-hook");
		}
		catch
		{
			return false;
		}
	}

	public static string Install()
	{
		Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
		JsonObject jsonObject = new JsonObject();
		if (File.Exists(SettingsPath))
		{
			string text = File.ReadAllText(SettingsPath);
			File.Copy(SettingsPath, SettingsPath + ".before-visualwinda", overwrite: true);
			if (!string.IsNullOrWhiteSpace(text))
			{
				JsonDocumentOptions documentOptions = new JsonDocumentOptions
				{
					CommentHandling = JsonCommentHandling.Skip,
					AllowTrailingCommas = true
				};
				jsonObject = (JsonNode.Parse(text, null, documentOptions) as JsonObject) ?? new JsonObject();
			}
		}
		RemoveOurs(jsonObject);
		JsonObject jsonObject2 = (JsonObject)(jsonObject["hooks"] = (jsonObject["hooks"] as JsonObject) ?? new JsonObject());
		string[] events = Events;
		foreach (string text2 in events)
		{
			JsonArray jsonArray = (JsonArray)(jsonObject2[text2] = (jsonObject2[text2] as JsonArray) ?? new JsonArray());
			JsonObject jsonObject3 = new JsonObject
			{
				["type"] = "command",
				["command"] = HookCommand,
				["timeout"] = ((text2 == "PermissionRequest") ? 120 : 10)
			};
			JsonObject jsonObject4 = new JsonObject();
			JsonNode reference = jsonObject3;
			jsonObject4["hooks"] = new JsonArray(new ReadOnlySpan<JsonNode>(ref reference));
			JsonObject jsonObject5 = jsonObject4;
			if (text2 == "PermissionRequest")
			{
				jsonObject5["matcher"] = "*";
			}
			jsonArray.Add(jsonObject5);
		}
		File.WriteAllText(SettingsPath, jsonObject.ToJsonString(new JsonSerializerOptions
		{
			WriteIndented = true,
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		}));
		return SettingsPath;
	}

	public static void Uninstall()
	{
		if (File.Exists(SettingsPath))
		{
			string json = File.ReadAllText(SettingsPath);
			JsonDocumentOptions documentOptions = new JsonDocumentOptions
			{
				CommentHandling = JsonCommentHandling.Skip,
				AllowTrailingCommas = true
			};
			if (JsonNode.Parse(json, null, documentOptions) is JsonObject jsonObject)
			{
				RemoveOurs(jsonObject);
				File.WriteAllText(SettingsPath, jsonObject.ToJsonString(new JsonSerializerOptions
				{
					WriteIndented = true,
					Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
				}));
			}
		}
	}

	private static void RemoveOurs(JsonObject root)
	{
		if (!(root["hooks"] is JsonObject jsonObject))
		{
			return;
		}
		foreach (string item in jsonObject.Select<KeyValuePair<string, JsonNode>, string>((KeyValuePair<string, JsonNode> k) => k.Key).ToList())
		{
			if (!(jsonObject[item] is JsonArray jsonArray))
			{
				continue;
			}
			foreach (JsonNode item2 in jsonArray.ToList())
			{
				if (!(item2?["hooks"] is JsonArray jsonArray2))
				{
					continue;
				}
				foreach (JsonNode item3 in jsonArray2.ToList())
				{
					if ((((string?)item3?["command"]) ?? "").Contains("--claude-hook"))
					{
						jsonArray2.Remove(item3);
					}
				}
				if (jsonArray2.Count == 0)
				{
					jsonArray.Remove(item2);
				}
			}
			if (jsonArray.Count == 0)
			{
				jsonObject.Remove(item);
			}
		}
		if (jsonObject.Count == 0)
		{
			root.Remove("hooks");
		}
	}
}
