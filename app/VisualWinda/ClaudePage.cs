using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class ClaudePage : UserControl, IIslandPage
{
	private readonly TextBlock _project;

	private readonly TextBlock _question;

	private readonly TextBlock _details;

	private readonly TextBlock _queue;

	private readonly StackPanel _root;

	private readonly StackPanel _permButtons;

	private readonly StackPanel _qPanel;

	private readonly Border _detailsCard;

	private readonly Dictionary<string, List<string>> _picked = new Dictionary<string, List<string>>();

	private readonly Queue<ClaudeRequest> _pending = new Queue<ClaudeRequest>();

	public ClaudeRequest Current { get; private set; }

	public string Title => "Claude Code";

	public Size PageSize
	{
		get
		{
			if (Current?.Questions == null)
			{
				return new Size(600.0, 236.0);
			}
			_root.Measure(new Size(600.0, double.PositiveInfinity));
			return new Size(600.0, Math.Min(560.0, _root.DesiredSize.Height + 4.0));
		}
	}

	private static Style S(FrameworkElement o, string k)
	{
		return (Style)o.FindResource(k);
	}

	public ClaudePage()
	{
		StackPanel obj = new StackPanel
		{
			Margin = new Thickness(20.0, 16.0, 20.0, 16.0)
		};
		StackPanel stackPanel = obj;
		_root = obj;
		StackPanel stackPanel2 = stackPanel;
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel3.Children.Add(new Border
		{
			Width = 26.0,
			Height = 26.0,
			CornerRadius = new CornerRadius(7.0),
			Background = new SolidColorBrush(Color.FromArgb(50, 217, 119, 87)),
			Child = new TextBlock
			{
				Text = "✳",
				FontFamily = new FontFamily("Segoe UI Symbol"),
				FontSize = 15.0,
				Foreground = new SolidColorBrush(Color.FromRgb(217, 119, 87)),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			}
		});
		stackPanel3.Children.Add(new TextBlock
		{
			Text = "Claude Code",
			Style = S(this, "T"),
			FontSize = 14.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
		});
		_project = new TextBlock
		{
			Style = S(this, "TFaint"),
			FontSize = 12.0,
			Margin = new Thickness(8.0, 1.0, 0.0, 0.0)
		};
		stackPanel3.Children.Add(_project);
		_queue = new TextBlock
		{
			Style = S(this, "TFaint"),
			Margin = new Thickness(10.0, 1.0, 0.0, 0.0)
		};
		stackPanel3.Children.Add(_queue);
		stackPanel2.Children.Add(stackPanel3);
		_question = new TextBlock
		{
			Style = S(this, "T"),
			FontSize = 13.5,
			Margin = new Thickness(0.0, 12.0, 0.0, 10.0),
			TextWrapping = TextWrapping.Wrap
		};
		stackPanel2.Children.Add(_question);
		_details = new TextBlock
		{
			FontFamily = new FontFamily("Cascadia Mono, Consolas"),
			FontSize = 12.5,
			TextWrapping = TextWrapping.Wrap,
			MaxHeight = 64.0,
			TextTrimming = TextTrimming.CharacterEllipsis
		};
		_details.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		_detailsCard = new Border
		{
			Style = S(this, "Card"),
			CornerRadius = new CornerRadius(12.0),
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			Child = _details
		};
		stackPanel2.Children.Add(_detailsCard);
		_qPanel = new StackPanel
		{
			Visibility = Visibility.Collapsed
		};
		stackPanel2.Children.Add(_qPanel);
		StackPanel obj2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		stackPanel = obj2;
		_permButtons = obj2;
		StackPanel stackPanel4 = stackPanel;
		Button button = new Button
		{
			Style = S(this, "Ghost"),
			Padding = new Thickness(12.0, 7.0, 12.0, 7.0),
			Content = new TextBlock
			{
				Text = "В терминале",
				Style = S(this, "TDim")
			}
		};
		button.Click += delegate
		{
			Answer("ask");
		};
		stackPanel4.Children.Add(button);
		Button button2 = new Button
		{
			Style = S(this, "Chip"),
			Content = "Запретить",
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			Padding = new Thickness(16.0, 7.0, 16.0, 7.0),
			Foreground = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 105, 97)),
			Background = new SolidColorBrush(Color.FromArgb(40, byte.MaxValue, 69, 58))
		};
		button2.Click += delegate
		{
			Answer("deny");
		};
		stackPanel4.Children.Add(button2);
		Button button3 = Ui.Primary(this, "Разрешить", delegate
		{
			Answer("allow");
		});
		button3.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
		button3.Padding = new Thickness(18.0, 7.0, 18.0, 7.0);
		stackPanel4.Children.Add(button3);
		stackPanel2.Children.Add(stackPanel4);
		base.Content = stackPanel2;
	}

	private static string Verb(string tool)
	{
		switch (tool)
		{
		case "Bash":
		case "PowerShell":
			return "выполнить команду";
		case "Write":
			return "создать файл";
		case "Edit":
		case "MultiEdit":
			return "изменить файл";
		case "Read":
			return "прочитать файл";
		case "WebFetch":
			return "открыть страницу";
		case "WebSearch":
			return "поискать в интернете";
		default:
			return null;
		}
	}

	public bool Enqueue(ClaudeRequest r)
	{
		if (Current == null)
		{
			Show(r);
			return true;
		}
		_pending.Enqueue(r);
		_queue.Text = string.Format(Loc.T("ещё {0}"), _pending.Count);
		return false;
	}

	private void Show(ClaudeRequest r)
	{
		Current = r;
		_project.Text = r.Project;
		string text = Verb(r.Tool);
		_question.Text = ((text != null) ? string.Format(Loc.T("Хочет {0} («{1}»). Разрешить?"), Loc.T(text), r.Tool) : string.Format(Loc.T("Хочет использовать «{0}». Разрешить?"), r.Tool));
		_details.Text = (string.IsNullOrEmpty(r.Details) ? "—" : r.Details);
		_queue.Text = ((_pending.Count > 0) ? string.Format(Loc.T("ещё {0}"), _pending.Count) : "");
		bool flag = r.Questions != null;
		Border detailsCard = _detailsCard;
		Visibility visibility2 = (_permButtons.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible));
		detailsCard.Visibility = visibility2;
		_qPanel.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (flag)
		{
			_question.Text = ((r.Questions.Count == 1) ? "Спрашивает:" : "Задаёт вопросы:");
			BuildQuestions(r);
		}
	}

	private void BuildQuestions(ClaudeRequest r)
	{
		_qPanel.Children.Clear();
		_picked.Clear();
		foreach (ClaudeQuestion question in r.Questions)
		{
			ClaudeQuestion qq = question;
			_qPanel.Children.Add(new TextBlock
			{
				Text = (string.IsNullOrEmpty(question.Header) ? "" : (question.Header + " · ")) + question.Text,
				Style = S(this, "T"),
				FontWeight = FontWeights.SemiBold,
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
			});
			WrapPanel opts = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
			};
			foreach (var option in question.Options)
			{
				string item = option.label;
				string item2 = option.description;
				string lb = item;
				Button button = Ui.Chip(this, item, delegate
				{
				});
				button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
				button.Padding = new Thickness(12.0, 6.0, 12.0, 6.0);
				if (!string.IsNullOrEmpty(item2))
				{
					button.ToolTip = item2;
				}
				button.Click += delegate
				{
					if (!_picked.TryGetValue(qq.Text, out var value))
					{
						value = (_picked[qq.Text] = new List<string>());
					}
					if (qq.Multi)
					{
						if (value.Contains(lb))
						{
							value.Remove(lb);
						}
						else
						{
							value.Add(lb);
						}
					}
					else
					{
						value.Clear();
						value.Add(lb);
					}
					foreach (Button child in opts.Children)
					{
						child.SetResourceReference(Control.BackgroundProperty, value.Contains((string)child.Tag) ? "AccentSoftBrush" : "CardBrush");
					}
					TrySubmit(r);
				};
				button.Tag = item;
				opts.Children.Add(button);
			}
			_qPanel.Children.Add(opts);
		}
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Button button2 = new Button
		{
			Style = S(this, "Ghost"),
			Padding = new Thickness(12.0, 7.0, 12.0, 7.0),
			Content = new TextBlock
			{
				Text = "Ответить в терминале",
				Style = S(this, "TDim")
			}
		};
		button2.Click += delegate
		{
			Answer("ask");
		};
		stackPanel.Children.Add(button2);
		if (r.Questions.Count > 1 || r.Questions.Any((ClaudeQuestion x) => x.Multi))
		{
			Button button3 = Ui.Primary(this, "Отправить", delegate
			{
				Submit(r);
			});
			button3.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
			stackPanel.Children.Add(button3);
		}
		_qPanel.Children.Add(stackPanel);
	}

	private void TrySubmit(ClaudeRequest r)
	{
		if (r.Questions.Count == 1 && !r.Questions[0].Multi)
		{
			Submit(r);
		}
	}

	private void Submit(ClaudeRequest r)
	{
		if (r.Questions.Any((ClaudeQuestion q) => !_picked.TryGetValue(q.Text, out var value) || value.Count == 0))
		{
			_question.Text = "Выберите ответ на каждый вопрос";
			return;
		}
		JsonObject jsonObject = new JsonObject();
		foreach (ClaudeQuestion question in r.Questions)
		{
			jsonObject[question.Text] = string.Join(", ", _picked[question.Text]);
		}
		Answer("answers:" + jsonObject.ToJsonString());
		Hub.Island.ShowActivity(null, "#D97757", "Ответ отправлен", string.Join(" · ", _picked.Values.Select((List<string> v) => string.Join(", ", v))), null, 2.5, force: false, null, eyes: false, null, round: false, claude: true);
	}

	public void Answer(string a)
	{
		ClaudeRequest current = Current;
		if (current != null)
		{
			current.Answer.TrySetResult(a);
			Next();
		}
	}

	public void CancelAll()
	{
		Current?.Answer.TrySetResult("ask");
		while (_pending.Count > 0)
		{
			_pending.Dequeue().Answer.TrySetResult("ask");
		}
		Current = null;
	}

	public new void Drop(ClaudeRequest r)
	{
		if (Current == r)
		{
			Next();
		}
	}

	private void Next()
	{
		Current = null;
		if (_pending.Count > 0)
		{
			Show(_pending.Dequeue());
			Hub.Island.RefreshSize();
		}
		else
		{
			Hub.Island.Collapse();
		}
	}

	public void OnShown()
	{
	}

	public void OnHidden()
	{
	}
}
