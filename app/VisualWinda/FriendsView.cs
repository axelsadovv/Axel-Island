using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public sealed class FriendsView : Border
{
	private sealed class Node
	{
		public Grid El;

		public Border Ava;

		public TextBlock Name;

		public TextBlock Sub;

		public Ellipse Dot;

		public ScaleTransform Scale;

		public int Ring;

		public double Angle;

		public double TargetAngle;

		public double Push;

		public double R;

		public bool Seen;

		public double X;

		public double Y;

		public List<Sat> Sats = new List<Sat>();

		public string SatKey = "";

		public bool Ghost;

		public Ellipse Dash;
	}

	private sealed class Sat
	{
		public string Login;

		public FrameworkElement El;

		public Line Ln;

		public double X;

		public double Y;
	}

	private readonly double OrbitH;

	private readonly bool _compact;

	private static readonly List<WeakReference<FriendsView>> _views = new List<WeakReference<FriendsView>>();

	private static readonly double[] Radii = new double[3] { 84.0, 146.0, 208.0 };

	private const double Spin = 1.0 / 150.0;

	private readonly FrameworkElement _owner;

	private readonly StackPanel _root = new StackPanel();

	private readonly Grid _orbitArea = new Grid
	{
		ClipToBounds = true
	};

	private readonly Canvas _canvas = new Canvas();

	private readonly Grid _center = new Grid
	{
		Width = 120.0,
		Height = 110.0
	};

	private readonly TextBlock _hint;

	private readonly Border _chat = new Border
	{
		Width = 0.0,
		CornerRadius = new CornerRadius(20.0),
		ClipToBounds = true,
		HorizontalAlignment = HorizontalAlignment.Right,
		Margin = new Thickness(0.0, 10.0, 0.0, 10.0)
	};

	private readonly StackPanel _below = new StackPanel();

	private readonly DispatcherTimer _waitTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(5L)
	};

	private readonly Dictionary<string, Node> _nodes = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);

	private readonly List<Ellipse> _rings = new List<Ellipse>();

	private DateTime _last = DateTime.Now;

	private double _t;

	private bool _hooked;

	private string _chatWith;

	private StackPanel _msgs;

	private ScrollViewer _msgScroll;

	private TextBox _input;

	private TextBlock _chatStatus;

	public static bool OpenMail;

	private Button _mailBtn;

	private Border _mailBadge;

	private TextBlock _mailCount;

	private Border _mailPanel;

	private StackPanel _mailList;

	private bool _builtOnce;

	private static readonly Random _rnd = new Random();

	private bool _wasConnected = true;

	private TextBlock _sendLine;

	private static readonly Dictionary<string, string> Drafts = new Dictionary<string, string>();

	private TextBox _addBox;

	private TextBlock _addMsg;

	private bool _addFor;

	private bool _profileMore;

	private static string _regText = "";

	private static bool _regErr;

	private static string _regHint;

	private static string _regDraft = "";

	private static bool _agree;

	private static bool _signIn;

	private static string _codeDraft = "";

	private Action _regHook;

	private TextBlock _noteLine;

	private DispatcherTimer _noteTimer;

	private static Brush Warn => new SolidColorBrush((Color)ColorConverter.ConvertFromString(ThemeManager.IsLight ? "#D70015" : "#FF6961"));

	private static event Action RegState;

	public static string VisibleChat()
	{
		foreach (WeakReference<FriendsView> view in _views)
		{
			if (view.TryGetTarget(out var target) && target.IsVisible && target._chatWith != null && target._chat.Width > 100.0)
			{
				return target._chatWith;
			}
		}
		return null;
	}

	public static async void SendFilesTo(string login, string[] files)
	{
		string text = await FriendFiles.Send(login, files);
		if (text != null && !PageNote(Loc.T("Не отправилось") + ": " + Loc.T(text)))
		{
			Hub.Island?.ShowActivity("", "#FF453A", "Не отправилось", text, null, 4.0, force: true);
		}
	}

	public static bool ChatShownFor(string login)
	{
		FriendsView target;
		return _views.Any((WeakReference<FriendsView> w) => w.TryGetTarget(out target) && target.IsVisible && Friends.Same(target._chatWith, login) && target._chat.Width > 100.0);
	}

	public FriendsView(FrameworkElement owner, bool compact = false)
	{
		_owner = owner;
		_compact = compact;
		OrbitH = (compact ? 420 : 540);
		_orbitArea.Height = OrbitH;
		_views.Add(new WeakReference<FriendsView>(this));
		base.Tag = "vwcard";
		base.Background = Brushes.Transparent;
		Child = _root;
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(2.0, 2.0, 0.0, 6.0)
		};
		stackPanel.Children.Add(T("Сообщество", 26.0, FontWeights.Bold, "FgBrush"));
		TextBlock textBlock = T("/  Друзья, их активность и заявки", 13.0, FontWeights.Normal, "FgFaintBrush");
		textBlock.Margin = new Thickness(12.0, 9.0, 0.0, 0.0);
		stackPanel.Children.Add(textBlock);
		if (!compact)
		{
			_root.Children.Add(stackPanel);
		}
		_orbitArea.ColumnDefinitions.Add(new ColumnDefinition());
		_orbitArea.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Grid grid = new Grid
		{
			Children = { (UIElement)_canvas }
		};
		_hint = T("", 12.0, FontWeights.Normal, "FgFaintBrush");
		_hint.HorizontalAlignment = HorizontalAlignment.Center;
		_hint.VerticalAlignment = VerticalAlignment.Bottom;
		_hint.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
		grid.Children.Add(_hint);
		if (compact)
		{
			BuildMailbox(grid);
		}
		_orbitArea.Children.Add(grid);
		Grid.SetColumn(_chat, 1);
		_orbitArea.Children.Add(_chat);
		_root.Children.Add(_orbitArea);
		double[] radii = Radii;
		foreach (double num in radii)
		{
			Ellipse ellipse = new Ellipse
			{
				Width = num * 2.0,
				Height = num * 2.0,
				StrokeThickness = 1.0,
				IsHitTestVisible = false
			};
			ellipse.SetResourceReference(Shape.StrokeProperty, "DividerBrush");
			_rings.Add(ellipse);
			_canvas.Children.Add(ellipse);
		}
		_canvas.Children.Add(_center);
		_waitTimer.Tick += delegate
		{
			if (Friends.HasProfile && !Friends.Connected)
			{
				BuildCenter();
			}
		};
		_canvas.SizeChanged += delegate
		{
			Layout(0.0);
		};
		_root.Children.Add(new Border
		{
			Height = 1.0,
			Margin = (compact ? new Thickness(0.0, 2.0, 0.0, 12.0) : new Thickness(0.0, 4.0, 0.0, 18.0))
		}.Also(delegate(Border b)
		{
			b.SetResourceReference(Border.BackgroundProperty, "DividerBrush");
		}));
		_root.Children.Add(_below);
		base.Loaded += delegate
		{
			Hook(on: true);
		};
		base.Unloaded += delegate
		{
			Hook(on: false);
		};
		base.IsVisibleChanged += delegate
		{
			Hook(base.IsVisible);
		};
		Rebuild();
	}

	private void Hook(bool on)
	{
		if (on == _hooked)
		{
			return;
		}
		_hooked = on;
		if (on)
		{
			_waitTimer.Start();
			Friends.RegisterStep += OnStep;
			Friends.Changed += Rebuild;
			Friends.Message += OnMessage;
			Friends.Unsent += OnUnsent;
			FriendFiles.Progress += OnSendProgress;
			CompositionTarget.Rendering += Tick;
			_last = DateTime.Now;
			Rebuild();
			if (Friends.OpenChat != null && Friends.List.Any((FriendInfo f) => Friends.Same(f.Login, Friends.OpenChat)))
			{
				OpenChat(Friends.OpenChat);
			}
			if (OpenMail && _mailPanel != null)
			{
				OpenMail = false;
				_mailPanel.Visibility = Visibility.Visible;
				UpdateMailbox();
			}
		}
		else
		{
			_waitTimer.Stop();
			Friends.RegisterStep -= OnStep;
			Friends.Changed -= Rebuild;
			Friends.Message -= OnMessage;
			Friends.Unsent -= OnUnsent;
			FriendFiles.Progress -= OnSendProgress;
			CompositionTarget.Rendering -= Tick;
		}
	}

	private void Rebuild()
	{
		int num = ((!_compact) ? 1 : 0);
		int num2 = _root.Children.IndexOf(_below);
		int num3 = (Friends.HasProfile ? (_root.Children.Count - 1) : num);
		if (num2 >= 0 && num2 != num3)
		{
			_root.Children.RemoveAt(num2);
			_root.Children.Insert(num3, _below);
		}
		BuildCenter();
		BuildNodes();
		BuildBelow();
		UpdateMailbox();
		if (_chatWith != null)
		{
			UpdateChatHeader();
		}
		if (Friends.Connected && !_wasConnected && _chatWith != null)
		{
			Friends.MarkRead(_chatWith);
			LoadHistory(_chatWith);
		}
		_wasConnected = Friends.Connected;
	}

	public static void ConsumeOpenMail()
	{
		foreach (WeakReference<FriendsView> view in _views)
		{
			if (OpenMail && view.TryGetTarget(out var target) && target.IsVisible && target._mailPanel != null)
			{
				OpenMail = false;
				target._mailPanel.Visibility = Visibility.Visible;
				target.UpdateMailbox();
			}
		}
	}

	private void BuildMailbox(Grid host)
	{
		Grid grid = new Grid();
		grid.Children.Add(new TextBlock
		{
			Text = "\ue715",
			FontFamily = (FontFamily)_owner.FindResource("IconFont"),
			FontSize = 16.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		}.Also(delegate(TextBlock t)
		{
			t.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		}));
		_mailCount = new TextBlock
		{
			FontSize = 10.0,
			FontWeight = FontWeights.Bold,
			Foreground = Brushes.White,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		_mailBadge = new Border
		{
			MinWidth = 17.0,
			Height = 17.0,
			CornerRadius = new CornerRadius(8.5),
			Padding = new Thickness(4.0, 0.0, 4.0, 0.0),
			Background = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 59, 48)),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, -5.0, -7.0, 0.0),
			Child = _mailCount,
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false
		};
		grid.Children.Add(_mailBadge);
		_mailBtn = new Button
		{
			Style = (Style)_owner.FindResource("Ghost"),
			Width = 38.0,
			Height = 38.0,
			Padding = new Thickness(0.0),
			Content = grid,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(4.0, 6.0, 0.0, 0.0),
			ToolTip = "Заявки в друзья"
		};
		_mailBtn.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		_mailBtn.Click += delegate
		{
			_mailPanel.Visibility = ((_mailPanel.Visibility == Visibility.Visible) ? Visibility.Collapsed : Visibility.Visible);
			UpdateMailbox();
		};
		_mailList = new StackPanel();
		Border border = new Border
		{
			CornerRadius = new CornerRadius(16.0),
			Padding = new Thickness(14.0, 12.0, 12.0, 6.0),
			Child = _mailList
		};
		border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		_mailPanel = new Border
		{
			CornerRadius = new CornerRadius(16.0),
			Width = 330.0,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(4.0, 50.0, 0.0, 0.0),
			Child = border,
			Visibility = Visibility.Collapsed,
			BorderThickness = new Thickness(1.0)
		};
		_mailPanel.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		_mailPanel.SetResourceReference(Border.BorderBrushProperty, "DividerBrush");
		host.Children.Add(_mailPanel);
		host.Children.Add(_mailBtn);
	}

	private void UpdateMailbox()
	{
		if (_mailBtn == null)
		{
			return;
		}
		int count = Friends.Incoming.Count;
		_mailBtn.Visibility = ((!Friends.HasProfile) ? Visibility.Collapsed : Visibility.Visible);
		_mailBadge.Visibility = ((count <= 0) ? Visibility.Collapsed : Visibility.Visible);
		_mailCount.Text = ((count > 9) ? "9+" : count.ToString());
		_mailBtn.ToolTip = ((count > 0) ? string.Format(Loc.T("Заявки в друзья: {0}"), count) : Loc.T("Заявок в друзья нет"));
		if (!Friends.HasProfile)
		{
			_mailPanel.Visibility = Visibility.Collapsed;
		}
		if (_mailPanel.Visibility != 0)
		{
			return;
		}
		_mailList.Children.Clear();
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
		grid.Children.Add(T("Заявки в друзья", 14.0, FontWeights.SemiBold, "FgBrush").Also(delegate(TextBlock t)
		{
			t.VerticalAlignment = VerticalAlignment.Center;
		}));
		Button button = IconBtn("\ue711", "Закрыть", delegate
		{
			_mailPanel.Visibility = Visibility.Collapsed;
		});
		button.Width = 28.0;
		button.Height = 28.0;
		button.HorizontalAlignment = HorizontalAlignment.Right;
		grid.Children.Add(button);
		_mailList.Children.Add(grid);
		if (count == 0)
		{
			_mailList.Children.Add(Faint("Новых заявок нет").Also(delegate(TextBlock t)
			{
				t.Margin = new Thickness(0.0, 0.0, 0.0, 10.0);
			}));
		}
		foreach (var item in Friends.Incoming)
		{
			var (login, ava) = item;
			_mailList.Children.Add(RequestRow(login, ava, ("Принять", true, () => Friends.Accept(login)), ("Отклонить", false, () => Friends.Decline(login))));
		}
	}

	private void BuildCenter()
	{
		_center.Children.Clear();
		StackPanel stackPanel = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center
		};
		double num = 64.0;
		Ellipse ellipse = new Ellipse
		{
			Width = 150.0,
			Height = 150.0,
			IsHitTestVisible = false,
			Margin = new Thickness(-43.0, -43.0, -43.0, -43.0)
		};
		Color color = Accent();
		ellipse.Fill = new RadialGradientBrush(Color.FromArgb(90, color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B));
		Grid grid = new Grid
		{
			Width = num,
			Height = num,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		grid.Children.Add(ellipse);
		FrameworkElement frameworkElement = AvatarCircle(Friends.HasProfile ? Friends.Me : "?", Friends.HasProfile ? Friends.MyAva : 0, num, big: true);
		grid.Children.Add(frameworkElement);
		if (Friends.HasProfile)
		{
			frameworkElement.Cursor = Cursors.Hand;
			frameworkElement.ToolTip = "Сменить аватарку";
			frameworkElement.MouseLeftButtonUp += delegate
			{
				PickAvatar();
			};
		}
		stackPanel.Children.Add(grid);
		TextBlock textBlock = T(Friends.HasProfile ? Friends.Me : "Это вы", 12.0, FontWeights.SemiBold, "FgBrush");
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		textBlock.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
		stackPanel.Children.Add(textBlock);
		if (Friends.HasProfile && (!Friends.Connected || Friends.Invisible))
		{
			bool flag = !Friends.Connected && (Friends.AuthLost || Friends.OfflineFor > 20.0);
			TextBlock textBlock2 = T(Friends.Connected ? "невидимка" : (Friends.AuthLost ? "сервер не узнал ваш профиль" : (flag ? "нет связи с сервером" : "подключаюсь…")), flag ? 11.5 : 10.0, FontWeights.Normal, "FgFaintBrush");
			textBlock2.HorizontalAlignment = HorizontalAlignment.Center;
			if (flag)
			{
				textBlock2.Foreground = Warn;
				textBlock2.ToolTip = (Friends.AuthLost ? "Если профиль удалили, выйдите из него в настройках «Сообщества» и создайте новый" : "Пробую подключиться сам. Если долго не выходит, сервер может не пускать провайдер: попробуйте другой интернет");
			}
			stackPanel.Children.Add(textBlock2);
			if (flag)
			{
				Button button = Ui.Chip(_owner, "Подключиться сейчас", delegate
				{
					Friends.Reconnect();
				});
				button.HorizontalAlignment = HorizontalAlignment.Center;
				button.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
				stackPanel.Children.Add(button);
			}
		}
		_center.Children.Add(stackPanel);
	}

	private void BuildNodes()
	{
		List<FriendInfo> list = (Friends.HasProfile ? Friends.List : new List<FriendInfo>());
		List<(string, int)> list2 = (List<(string, int)>)(Friends.HasProfile ? ((IList)Friends.Outgoing.Where(((string login, int ava) o) => !list.Any((FriendInfo f) => Friends.Same(f.Login, o.login))).ToList()) : ((IList)new List<(string, int)>()));
		HashSet<string> alive = new HashSet<string>(list.Select((FriendInfo f) => f.Login).Concat(list2.Select<(string, int), string>(((string login, int ava) o) => "out:" + o.login)), StringComparer.OrdinalIgnoreCase);
		List<Node> list3 = new List<Node>();
		List<Node> list4 = new List<Node>();
		foreach (string item3 in _nodes.Keys.Where((string k) => !alive.Contains(k)).ToList())
		{
			Node i = _nodes[item3];
			_nodes.Remove(item3);
			DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(220L));
			doubleAnimation.Completed += delegate
			{
				_canvas.Children.Remove(i.El);
			};
			i.El.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
			ClearSats(i);
		}
		foreach (FriendInfo item4 in list)
		{
			if (!_nodes.TryGetValue(item4.Login, out var value))
			{
				value = MakeNode(item4.Login);
				_nodes[item4.Login] = value;
				_canvas.Children.Add(value.El);
			}
			value.Ring = ((item4.Game == null) ? (item4.Online ? 1 : 2) : 0);
			FillNode(value, item4);
		}
		foreach (var item5 in list2)
		{
			string item = item5.Item1;
			int item2 = item5.Item2;
			string key = "out:" + item;
			if (!_nodes.TryGetValue(key, out var value2))
			{
				value2 = MakeNode(item, ghost: true);
				_nodes[key] = value2;
				_canvas.Children.Add(value2.El);
			}
			value2.Ring = 2;
			FillGhost(value2, item, item2);
		}
		int ring;
		for (ring = 0; ring < 3; ring++)
		{
			List<string> list5 = alive.Where((string k) => _nodes[k].Ring == ring).OrderBy<string, string>((string k) => (!k.StartsWith("out:")) ? k : k.Substring(4), StringComparer.OrdinalIgnoreCase).ToList();
			for (int j = 0; j < list5.Count; j++)
			{
				Node node = _nodes[list5[j]];
				double num = -Math.PI / 2.0 + (double)ring * 0.6 + (double)(j * 2) * Math.PI / (double)list5.Count;
				if (!node.Seen)
				{
					node.Angle = num;
					node.R = Radii[ring];
					node.Seen = true;
					if (node.Ghost && _builtOnce)
					{
						node.El.Opacity = 0.0;
						list4.Add(node);
					}
					else
					{
						PopIn(node);
						if (_builtOnce)
						{
							list3.Add(node);
						}
					}
				}
				node.TargetAngle = num;
			}
		}
		_hint.Text = ((!Friends.HasProfile) ? "" : ((list.Count == 0 && list2.Count == 0) ? "Добавьте друга по логину — и он появится на орбите" : ""));
		Layout(0.0);
		foreach (Node item6 in list3)
		{
			Burst(item6.X, item6.Y);
		}
		foreach (Node item7 in list4)
		{
			Fly(item7);
		}
		if (Friends.HasState)
		{
			_builtOnce = true;
		}
	}

	private Node MakeNode(string login, bool ghost = false)
	{
		Node i = new Node
		{
			El = new Grid
			{
				Width = 110.0,
				Cursor = Cursors.Hand,
				Background = Brushes.Transparent
			}
		};
		i.Scale = new ScaleTransform(1.0, 1.0);
		i.El.RenderTransformOrigin = new Point(0.5, 0.3);
		i.El.RenderTransform = i.Scale;
		StackPanel stackPanel = new StackPanel();
		Grid grid = new Grid
		{
			Width = 46.0,
			Height = 46.0,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		i.Ava = new Border();
		grid.Children.Add(i.Ava);
		i.Dot = new Ellipse
		{
			Width = 12.0,
			Height = 12.0,
			StrokeThickness = 2.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, -1.0, -1.0)
		};
		i.Dot.Stroke = new SolidColorBrush(Color.FromRgb(22, 22, 24));
		grid.Children.Add(i.Dot);
		stackPanel.Children.Add(grid);
		i.Name = T(login, 11.0, FontWeights.SemiBold, "FgBrush");
		i.Name.HorizontalAlignment = HorizontalAlignment.Center;
		i.Name.Margin = new Thickness(0.0, 5.0, 0.0, 0.0);
		i.Sub = T("", 10.0, FontWeights.Normal, "FgFaintBrush");
		i.Sub.HorizontalAlignment = HorizontalAlignment.Center;
		i.Sub.MaxWidth = 108.0;
		stackPanel.Children.Add(i.Name);
		stackPanel.Children.Add(i.Sub);
		i.El.Children.Add(stackPanel);
		i.El.MouseEnter += delegate
		{
			Zoom(i, 1.12);
		};
		i.El.MouseLeave += delegate
		{
			Zoom(i, 1.0);
		};
		if (ghost)
		{
			i.Ghost = true;
			i.El.Cursor = Cursors.Arrow;
			i.El.ToolTip = string.Format(Loc.T("Заявка отправлена. Как только {0} примет её, он станет другом. Правый клик — отменить"), login);
			i.Dash = new Ellipse
			{
				Width = 54.0,
				Height = 54.0,
				StrokeThickness = 1.6,
				StrokeDashArray = new DoubleCollection { 3.0, 3.0 },
				IsHitTestVisible = false,
				Margin = new Thickness(-4.0)
			};
			i.Dash.Stroke = new SolidColorBrush(Accent());
			i.Dash.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(0.0, -24.0, TimeSpan.FromSeconds(2.4))
			{
				RepeatBehavior = RepeatBehavior.Forever
			});
			grid.Children.Add(i.Dash);
		}
		else
		{
			i.El.MouseLeftButtonUp += delegate
			{
				OpenChat(login);
			};
		}
		i.El.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
			NodeMenu(i.El, login, ghost);
		};
		return i;
	}

	private void NodeMenu(FrameworkElement target, string login, bool ghost)
	{
		ContextMenu contextMenu = new ContextMenu
		{
			PlacementTarget = target,
			Placement = PlacementMode.Bottom
		};
		if (ghost)
		{
			contextMenu.Items.Add(Item("Отменить заявку", async delegate
			{
				string text3 = await Friends.Remove(login);
				Toast(text3 ?? string.Format(Loc.T("Заявка для {0} отменена"), login));
			}));
		}
		else
		{
			contextMenu.Items.Add(Item("Написать", delegate
			{
				OpenChat(login);
			}));
			contextMenu.Items.Add(new Separator());
			MenuItem menuItem = Item("Удалить из друзей", null);
			menuItem.Items.Add(Item(string.Format(Loc.T("Да, удалить {0}"), login), async delegate
			{
				if (Friends.Same(_chatWith ?? "", login))
				{
					CloseChat();
				}
				string text2 = await Friends.Remove(login);
				if (text2 != null)
				{
					Toast(text2);
				}
			}));
			contextMenu.Items.Add(menuItem);
		}
		contextMenu.IsOpen = true;
		static MenuItem Item(string text, Action act)
		{
			MenuItem menuItem2 = new MenuItem
			{
				Header = text
			};
			if (act != null)
			{
				menuItem2.Click += delegate
				{
					act();
				};
			}
			return menuItem2;
		}
	}

	private void FillGhost(Node n, string login, int ava)
	{
		if (n.Ava.Child == null)
		{
			n.Ava.Child = AvatarCircle(login, ava, 46.0, big: false).Also(delegate(FrameworkElement c)
			{
				c.Opacity = 0.5;
			});
		}
		n.Dot.Visibility = Visibility.Collapsed;
		n.Name.Opacity = 0.7;
		n.Sub.Text = "ждёт ответа…";
		n.Sub.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
	}

	private void Fly(Node n)
	{
		double actualWidth = _canvas.ActualWidth;
		double actualHeight = _canvas.ActualHeight;
		if (actualWidth <= 0.0)
		{
			n.El.Opacity = 1.0;
			PopIn(n);
			return;
		}
		double x0 = actualWidth / 2.0;
		double y0 = actualHeight / 2.0 - 6.0;
		double x1 = n.X;
		double y1 = n.Y;
		double num = (x0 + x1) / 2.0;
		double num2 = (y0 + y1) / 2.0;
		double num3 = x1 - x0;
		double num4 = y1 - y0;
		double cxp = num - num4 * 0.35;
		double cyp = num2 + num3 * 0.35;
		Color acc = Accent();
		TextBlock plane = new TextBlock
		{
			Text = "\ue724",
			FontFamily = (FontFamily)_owner.FindResource("IconFont"),
			FontSize = 22.0,
			Foreground = new SolidColorBrush(acc),
			IsHitTestVisible = false,
			RenderTransformOrigin = new Point(0.5, 0.5)
		};
		RotateTransform rot = new RotateTransform();
		plane.RenderTransform = rot;
		Panel.SetZIndex(plane, 10000);
		_canvas.Children.Add(plane);
		double dur = ((App.TestMode && Environment.GetEnvironmentVariable("VW_SLOWBURST") != null) ? 6.0 : 0.75);
		DateTime start = DateTime.Now;
		int dots = 0;
		EventHandler tick = null;
		tick = delegate
		{
			double num5 = Math.Min(1.0, (DateTime.Now - start).TotalSeconds / dur);
			double num6 = 1.0 - Math.Pow(1.0 - num5, 3.0);
			double num7 = 1.0 - num6;
			double num8 = num7 * num7 * x0 + 2.0 * num7 * num6 * cxp + num6 * num6 * x1;
			double num9 = num7 * num7 * y0 + 2.0 * num7 * num6 * cyp + num6 * num6 * y1;
			double x2 = 2.0 * num7 * (cxp - x0) + 2.0 * num6 * (x1 - cxp);
			double y2 = 2.0 * num7 * (cyp - y0) + 2.0 * num6 * (y1 - cyp);
			rot.Angle = Math.Atan2(y2, x2) * 180.0 / Math.PI;
			Canvas.SetLeft(plane, num8 - 11.0);
			Canvas.SetTop(plane, num9 - 14.0);
			if ((int)(num6 * 14.0) > dots && num6 < 0.97)
			{
				dots++;
				Ellipse d = new Ellipse
				{
					Width = 4.0,
					Height = 4.0,
					Fill = new SolidColorBrush(acc),
					IsHitTestVisible = false
				};
				Canvas.SetLeft(d, num8 - 2.0);
				Canvas.SetTop(d, num9 - 2.0);
				Panel.SetZIndex(d, 9999);
				_canvas.Children.Add(d);
				DoubleAnimation doubleAnimation = new DoubleAnimation(0.8, 0.0, TimeSpan.FromSeconds(dur * 1.3));
				doubleAnimation.Completed += delegate
				{
					_canvas.Children.Remove(d);
				};
				d.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
			}
			if (!(num5 < 1.0))
			{
				CompositionTarget.Rendering -= tick;
				DoubleAnimation doubleAnimation2 = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(180L));
				doubleAnimation2.Completed += delegate
				{
					_canvas.Children.Remove(plane);
				};
				plane.BeginAnimation(UIElement.OpacityProperty, doubleAnimation2);
				n.El.Opacity = 1.0;
				PopIn(n);
				Burst(n.X, n.Y);
			}
		};
		CompositionTarget.Rendering += tick;
	}

	private void FillNode(Node n, FriendInfo f)
	{
		FrameworkElement frameworkElement = AvatarCircle(f.Login, f.Ava, 46.0, big: false);
		n.Ava.Child = null;
		if (f.Unread <= 0)
		{
			n.Ava.Child = frameworkElement;
		}
		else
		{
			Border border = new Border
			{
				Background = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 69, 58)),
				CornerRadius = new CornerRadius(9.0),
				MinWidth = 18.0,
				Height = 18.0,
				Padding = new Thickness(5.0, 0.0, 5.0, 0.0),
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, -4.0, -6.0, 0.0)
			};
			border.Child = new TextBlock
			{
				Text = ((f.Unread > 9) ? "9+" : f.Unread.ToString()),
				Foreground = Brushes.White,
				FontSize = 10.0,
				FontWeight = FontWeights.Bold,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			Grid grid = new Grid();
			grid.Children.Add(frameworkElement);
			grid.Children.Add(border);
			n.Ava.Child = grid;
		}
		n.Dot.Fill = new SolidColorBrush((f.Game != null) ? Color.FromRgb(48, 209, 88) : (f.Online ? Color.FromRgb(10, 132, byte.MaxValue) : Color.FromRgb(99, 99, 102)));
		n.Dot.Visibility = Visibility.Visible;
		n.Sub.Text = ((f.Game != null) ? (f.Game + ((f.Since > 0) ? (" · " + Friends.Ago(f.Since)) : "")) : (f.Online ? "в сети" : ((f.Seen > 0) ? ("был " + Friends.Ago(f.Seen) + " назад") : "не в сети")));
		n.Sub.SetResourceReference(TextBlock.ForegroundProperty, (f.Game != null) ? "AccentBrush" : "FgFaintBrush");
		n.El.Opacity = (f.Online ? 1.0 : 0.7);
	}

	private void UpdateSats(Node n, FriendInfo f, HashSet<string> mine)
	{
		List<(string, int)> list = f.FF.Where(((string login, int ava) x) => !Friends.Same(x.login, Friends.Me) && !mine.Contains(x.login)).Take(5).ToList();
		string text = string.Join(",", list.Select<(string, int), string>(((string login, int ava) x) => x.login + ":" + x.ava + ":" + (Friends.AvatarOf(x.login, x.ava) != null)));
		if (text == n.SatKey)
		{
			return;
		}
		n.SatKey = text;
		ClearSats(n);
		foreach (var item4 in list)
		{
			string item = item4.Item1;
			int item2 = item4.Item2;
			FrameworkElement frameworkElement = AvatarCircle(item, item2, 20.0, big: false);
			frameworkElement.Cursor = Cursors.Hand;
			frameworkElement.ToolTip = string.Format(Loc.T("Друг {0}: {1}"), f.Login, item) + "\n" + Loc.T("Нажмите, чтобы добавить в друзья");
			string who = item;
			frameworkElement.MouseLeftButtonUp += async delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				string text2 = await Friends.Add(who);
				Toast(text2 ?? string.Format(Loc.T("Заявка отправлена {0}"), who));
			};
			Line line = new Line
			{
				StrokeThickness = 1.2,
				IsHitTestVisible = false,
				Stroke = new SolidColorBrush(Color.FromArgb(55, byte.MaxValue, byte.MaxValue, byte.MaxValue))
			};
			Sat item3 = new Sat
			{
				Login = item,
				El = frameworkElement,
				Ln = line,
				X = n.X,
				Y = n.Y
			};
			_canvas.Children.Add(line);
			_canvas.Children.Add(frameworkElement);
			frameworkElement.Opacity = 0.0;
			line.Opacity = 0.0;
			frameworkElement.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(400L))
			{
				BeginTime = TimeSpan.FromMilliseconds(150L)
			});
			line.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(400L)));
			n.Sats.Add(item3);
		}
	}

	private void ClearSats(Node n)
	{
		foreach (Sat sat in n.Sats)
		{
			_canvas.Children.Remove(sat.El);
			_canvas.Children.Remove(sat.Ln);
		}
		n.Sats.Clear();
	}

	private void Burst(double x, double y)
	{
		if (App.TestMode)
		{
			try
			{
				File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_friends.txt"), DateTime.Now.ToString("HH:mm:ss.fff") + " burst\n");
			}
			catch
			{
			}
		}
		Color color = Accent();
		Ellipse ring = new Ellipse
		{
			Width = 46.0,
			Height = 46.0,
			StrokeThickness = 2.0,
			IsHitTestVisible = false,
			Stroke = new SolidColorBrush(color),
			RenderTransformOrigin = new Point(0.5, 0.5)
		};
		ScaleTransform scaleTransform = new ScaleTransform(1.0, 1.0);
		ring.RenderTransform = scaleTransform;
		Canvas.SetLeft(ring, x - 23.0);
		Canvas.SetTop(ring, y - 23.0);
		Panel.SetZIndex(ring, 9999);
		_canvas.Children.Add(ring);
		double num = ((!App.TestMode || Environment.GetEnvironmentVariable("VW_SLOWBURST") == null) ? 1 : 8);
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(900.0 * num);
		CubicEase easingFunction = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 2.6, timeSpan)
		{
			EasingFunction = easingFunction
		});
		scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, 2.6, timeSpan)
		{
			EasingFunction = easingFunction
		});
		DoubleAnimation doubleAnimation = new DoubleAnimation(0.9, 0.0, timeSpan);
		doubleAnimation.Completed += delegate
		{
			_canvas.Children.Remove(ring);
		};
		ring.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		Color[] array = new Color[4]
		{
			color,
			Color.FromRgb(48, 209, 88),
			Color.FromRgb(10, 132, byte.MaxValue),
			Colors.White
		};
		for (int i = 0; i < 14; i++)
		{
			double num2 = 4.0 + _rnd.NextDouble() * 6.0;
			Ellipse dot = new Ellipse
			{
				Width = num2,
				Height = num2,
				IsHitTestVisible = false,
				Fill = new SolidColorBrush(array[i % array.Length])
			};
			TranslateTransform translateTransform = new TranslateTransform();
			dot.RenderTransform = translateTransform;
			Canvas.SetLeft(dot, x - num2 / 2.0);
			Canvas.SetTop(dot, y - num2 / 2.0);
			Panel.SetZIndex(dot, 9999);
			_canvas.Children.Add(dot);
			double num3 = (double)(i * 2) * Math.PI / 14.0 + _rnd.NextDouble() * 0.4;
			double num4 = 45.0 + _rnd.NextDouble() * 40.0;
			TimeSpan timeSpan2 = TimeSpan.FromMilliseconds((double)(650 + _rnd.Next(350)) * num);
			translateTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Math.Cos(num3) * 18.0, Math.Cos(num3) * num4, timeSpan2)
			{
				EasingFunction = easingFunction
			});
			translateTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Math.Sin(num3) * 18.0, Math.Sin(num3) * num4, timeSpan2)
			{
				EasingFunction = easingFunction
			});
			DoubleAnimation doubleAnimation2 = new DoubleAnimation(1.0, 0.0, timeSpan2)
			{
				EasingFunction = new QuadraticEase
				{
					EasingMode = EasingMode.EaseIn
				}
			};
			doubleAnimation2.Completed += delegate
			{
				_canvas.Children.Remove(dot);
			};
			dot.BeginAnimation(UIElement.OpacityProperty, doubleAnimation2);
		}
	}

	private void PopIn(Node n)
	{
		ScaleTransform scale = n.Scale;
		double scaleX = (n.Scale.ScaleY = 0.2);
		scale.ScaleX = scaleX;
		BackEase easingFunction = new BackEase
		{
			EasingMode = EasingMode.EaseOut,
			Amplitude = 0.4
		};
		n.Scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.2, 1.0, TimeSpan.FromMilliseconds(420L))
		{
			EasingFunction = easingFunction
		});
		n.Scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.2, 1.0, TimeSpan.FromMilliseconds(420L))
		{
			EasingFunction = easingFunction
		});
	}

	private static void Zoom(Node n, double to)
	{
		CubicEase easingFunction = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		n.Scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(160L))
		{
			EasingFunction = easingFunction
		});
		n.Scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(160L))
		{
			EasingFunction = easingFunction
		});
	}

	private void Tick(object s, EventArgs e)
	{
		DateTime now = DateTime.Now;
		double dt = Math.Min(0.1, (now - _last).TotalSeconds);
		_last = now;
		Layout(dt);
	}

	private void Layout(double dt)
	{
		double actualWidth = _canvas.ActualWidth;
		double actualHeight = _canvas.ActualHeight;
		if (actualWidth <= 0.0)
		{
			return;
		}
		double num = actualWidth / 2.0;
		double num2 = actualHeight / 2.0 - 6.0;
		bool flag = _nodes.Values.Any((Node n) => n.Sats.Count > 0);
		double val = Math.Min(1.0, Math.Min((actualWidth - (double)(flag ? 170 : 110)) / (Radii[2] * 2.0 + 20.0), (actualHeight - (double)(flag ? 130 : 60)) / (Radii[2] * 2.0 + 20.0)));
		val = Math.Max(0.55, val);
		for (int i = 0; i < 3; i++)
		{
			double num3 = Rad(i, val);
			Ellipse ellipse = _rings[i];
			double width = (_rings[i].Height = num3 * 2.0);
			ellipse.Width = width;
			Canvas.SetLeft(_rings[i], num - num3);
			Canvas.SetTop(_rings[i], num2 - num3);
		}
		Canvas.SetLeft(_center, num - _center.Width / 2.0);
		Canvas.SetTop(_center, num2 - 32.0);
		_t += dt;
		List<Node> list = _nodes.Values.ToList();
		if (dt > 0.0)
		{
			for (int j = 0; j < list.Count; j++)
			{
				for (int k = j + 1; k < list.Count; k++)
				{
					Node node = list[j];
					Node node2 = list[k];
					double num5 = (node.X - node2.X) / 104.0;
					double num6 = (node.Y - node2.Y) / 78.0;
					double num7 = Math.Sqrt(num5 * num5 + num6 * num6);
					if (!(num7 >= 1.0))
					{
						double num8 = (1.0 - num7) * dt * 2.4;
						double num9 = Math.Sign((node.X - node2.X) * (0.0 - Math.Sin(node.Angle)) + (node.Y - node2.Y) * Math.Cos(node.Angle));
						if (num9 == 0.0)
						{
							num9 = 1.0;
						}
						double num10 = Math.Sign((node2.X - node.X) * (0.0 - Math.Sin(node2.Angle)) + (node2.Y - node.Y) * Math.Cos(node2.Angle));
						if (num10 == 0.0)
						{
							num10 = -1.0;
						}
						node.Push += num9 * num8 / Math.Max(1.0, node.R / 90.0);
						node2.Push += num10 * num8 / Math.Max(1.0, node2.R / 90.0);
					}
				}
			}
		}
		if (dt > 0.0)
		{
			foreach (Node item in list)
			{
				foreach (Sat sat in item.Sats)
				{
					foreach (Node item2 in list)
					{
						if (item2 != item && (Math.Pow((sat.X - item2.X) / 60.0, 2.0) + Math.Pow((sat.Y - item2.Y - 12.0) / 44.0, 2.0) < 1.0 || item2.Sats.Any((Sat t) => Math.Pow(t.X - sat.X, 2.0) + Math.Pow(t.Y - sat.Y, 2.0) < 676.0)))
						{
							double num11 = dt * 1.6;
							double num12 = Math.Sign((item.X - item2.X) * (0.0 - Math.Sin(item.Angle)) + (item.Y - item2.Y) * Math.Cos(item.Angle));
							if (num12 == 0.0)
							{
								num12 = 1.0;
							}
							double num13 = Math.Sign((item2.X - item.X) * (0.0 - Math.Sin(item2.Angle)) + (item2.Y - item.Y) * Math.Cos(item2.Angle));
							if (num13 == 0.0)
							{
								num13 = -1.0;
							}
							item.Push += num12 * num11 / Math.Max(1.0, item.R / 90.0);
							item2.Push += num13 * num11 / Math.Max(1.0, item2.R / 90.0);
						}
					}
				}
			}
		}
		foreach (Node item3 in list)
		{
			item3.TargetAngle += dt * (1.0 / 150.0) * 2.0 * Math.PI;
			item3.Push *= 1.0 - Math.Min(1.0, dt * 0.15);
			double num14 = item3.TargetAngle + item3.Push;
			double num15 = Math.Atan2(Math.Sin(num14 - item3.Angle), Math.Cos(num14 - item3.Angle));
			double num16 = ((dt <= 0.0) ? 1.0 : (1.0 - Math.Exp((0.0 - dt) * 4.0)));
			item3.Angle += num15 * num16;
			item3.R += (Rad(item3.Ring, val) - item3.R) * ((dt <= 0.0) ? 1.0 : num16);
			double num17 = num + Math.Cos(item3.Angle) * item3.R;
			double num18 = num2 + Math.Sin(item3.Angle) * item3.R;
			item3.X = num17;
			item3.Y = num18;
			Canvas.SetLeft(item3.El, num17 - item3.El.Width / 2.0);
			Canvas.SetTop(item3.El, num18 - 23.0);
			Panel.SetZIndex(item3.El, (int)num18);
			int count = item3.Sats.Count;
			if (count != 0)
			{
				double num19 = Math.Atan2(num18 - num2, num17 - num);
				double num20 = 46.0 + 18.0 * Math.Max(0.0, Math.Sin(num19));
				for (int l = 0; l < count; l++)
				{
					Sat sat2 = item3.Sats[l];
					double num21 = num19 + ((double)l - (double)(count - 1) / 2.0) * 0.52;
					double num22 = num17 + Math.Cos(num21) * num20;
					double num23 = num18 + Math.Sin(num21) * num20;
					sat2.X = num22;
					sat2.Y = num23;
					Canvas.SetLeft(sat2.El, num22 - 10.0);
					Canvas.SetTop(sat2.El, num23 - 10.0);
					sat2.Ln.X1 = num17 + Math.Cos(num21) * 24.0;
					sat2.Ln.Y1 = num18 + Math.Sin(num21) * 24.0;
					sat2.Ln.X2 = num22 - Math.Cos(num21) * 10.0;
					sat2.Ln.Y2 = num23 - Math.Sin(num21) * 10.0;
					Panel.SetZIndex(sat2.El, (int)num18 - 1);
					Panel.SetZIndex(sat2.Ln, (int)num18 - 2);
				}
			}
		}
	}

	private double Rad(int ring, double k)
	{
		if (!_compact)
		{
			return Math.Max(Radii[ring] * k, 86 + ring * 45);
		}
		return Math.Max(Radii[ring] * k, 84 + ring * 34);
	}

	private async void OpenChat(string login)
	{
		if (Friends.List.Any((FriendInfo f) => Friends.Same(f.Login, login)))
		{
			_chatWith = login;
			Friends.OpenChat = login;
			BuildChat();
			if (_chat.Width < 10.0)
			{
				_chat.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(0.0, 340.0, TimeSpan.FromMilliseconds(320L))
				{
					EasingFunction = new CubicEase
					{
						EasingMode = EasingMode.EaseOut
					}
				});
			}
			Friends.MarkRead(login);
			await LoadHistory(login);
			_input?.Focus();
		}
	}

	private async Task LoadHistory(string login)
	{
		List<FriendMsg> list = await Friends.History(login);
		if (_chatWith != login || _msgs == null)
		{
			return;
		}
		bool flag = _msgs.Children.OfType<FrameworkElement>().Any((FrameworkElement x) => x.Tag is FriendMsg);
		if (list == null && flag)
		{
			return;
		}
		_msgs.Children.Clear();
		if (list == null)
		{
			_msgs.Children.Add(Faint("Нет связи с сервером. Загружу переписку, когда она вернётся"));
			return;
		}
		if (list.Count == 0)
		{
			_msgs.Children.Add(Faint("Здесь пока пусто. Напишите что-нибудь"));
		}
		foreach (FriendMsg item in list)
		{
			_msgs.Children.Add(MsgEl(item));
		}
		_msgScroll.ScrollToBottom();
	}

	private void CloseChat()
	{
		_chatWith = null;
		Friends.OpenChat = null;
		DoubleAnimation animation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260L))
		{
			EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseIn
			}
		};
		_chat.BeginAnimation(FrameworkElement.WidthProperty, animation);
	}

	private void BuildChat()
	{
		_chat.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		Grid grid = new Grid
		{
			Width = 340.0
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition());
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		Grid grid2 = new Grid
		{
			Margin = new Thickness(14.0, 12.0, 8.0, 8.0)
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		FriendInfo friendInfo = Friends.List.First((FriendInfo x) => Friends.Same(x.Login, _chatWith));
		grid2.Children.Add(AvatarCircle(friendInfo.Login, friendInfo.Ava, 36.0, big: false));
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(T(friendInfo.Login, 14.0, FontWeights.SemiBold, "FgBrush"));
		_chatStatus = T("", 11.0, FontWeights.Normal, "FgFaintBrush");
		stackPanel.Children.Add(_chatStatus);
		Grid.SetColumn(stackPanel, 1);
		grid2.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel2.Children.Add(IconBtn("\ue74d", "Удалить из друзей", async delegate
		{
			if (MessageBox.Show(Window.GetWindow(this), string.Format(Loc.T("Удалить {0} из друзей? Переписка тоже пропадёт из списка."), _chatWith), Loc.T("Сообщество"), MessageBoxButton.YesNo) == MessageBoxResult.Yes)
			{
				string chatWith = _chatWith;
				CloseChat();
				string text = await Friends.Remove(chatWith);
				if (text != null)
				{
					Toast(text);
				}
			}
		}));
		stackPanel2.Children.Add(IconBtn("\ue711", "Закрыть", CloseChat));
		Grid.SetColumn(stackPanel2, 2);
		grid2.Children.Add(stackPanel2);
		grid.Children.Add(grid2);
		_msgs = new StackPanel
		{
			Margin = new Thickness(12.0, 4.0, 12.0, 8.0)
		};
		_msgs.Children.Add(Faint("Загружаю…"));
		_msgScroll = new ScrollViewer
		{
			Content = _msgs,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		Grid.SetRow(_msgScroll, 1);
		grid.Children.Add(_msgScroll);
		StackPanel stackPanel3 = new StackPanel
		{
			Margin = new Thickness(10.0, 0.0, 10.0, 10.0)
		};
		Grid grid3 = new Grid();
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition());
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Button button = IconBtn("\ue723", "Отправить файл (до 100 МБ, друг сможет скачать в течение суток). Можно просто перетащить файл на остров", PickFiles);
		button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
		grid3.Children.Add(button);
		_input = new TextBox
		{
			Tag = "Сообщение…",
			MaxLength = 500,
			Text = (Drafts.GetValueOrDefault(_chatWith.ToLowerInvariant()) ?? "")
		};
		string draftFor = _chatWith.ToLowerInvariant();
		TextBox inp = _input;
		inp.CaretIndex = inp.Text.Length;
		inp.TextChanged += delegate
		{
			Drafts[draftFor] = inp.Text;
		};
		Grid.SetColumn(_input, 1);
		_input.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				e.Handled = true;
				SendInput();
			}
		};
		grid3.Children.Add(_input);
		Button button2 = IconBtn("\ue724", "Отправить", SendInput);
		button2.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		Grid.SetColumn(button2, 2);
		grid3.Children.Add(button2);
		_noteLine = T("", 12.0, FontWeights.SemiBold, "AccentBrush");
		_noteLine.Margin = new Thickness(4.0, 0.0, 4.0, 6.0);
		_noteLine.Visibility = Visibility.Collapsed;
		stackPanel3.Children.Add(_noteLine);
		_sendLine = Faint("");
		_sendLine.Margin = new Thickness(4.0, 6.0, 0.0, 0.0);
		_sendLine.Visibility = Visibility.Collapsed;
		stackPanel3.Children.Add(grid3);
		stackPanel3.Children.Add(_sendLine);
		Grid.SetRow(stackPanel3, 2);
		grid.Children.Add(stackPanel3);
		_chat.Child = grid;
		UpdateChatHeader();
	}

	private void UpdateChatHeader()
	{
		FriendInfo friendInfo = Friends.List.FirstOrDefault((FriendInfo x) => Friends.Same(x.Login, _chatWith));
		if (friendInfo == null)
		{
			CloseChat();
		}
		else if (_chatStatus != null)
		{
			_chatStatus.Text = ((friendInfo.Game != null) ? ("играет в " + friendInfo.Game) : (friendInfo.Online ? "в сети" : ((friendInfo.Seen > 0) ? ("был " + Friends.Ago(friendInfo.Seen) + " назад") : "не в сети")));
			_chatStatus.SetResourceReference(TextBlock.ForegroundProperty, (friendInfo.Game != null) ? "AccentBrush" : "FgFaintBrush");
		}
	}

	private void PickFiles()
	{
		if (_chatWith != null)
		{
			OpenFileDialog openFileDialog = new OpenFileDialog
			{
				Multiselect = true,
				Title = string.Format(Loc.T("Файлы для {0}"), _chatWith)
			};
			if (openFileDialog.ShowDialog(Window.GetWindow(this)).GetValueOrDefault())
			{
				SendFilesTo(_chatWith, openFileDialog.FileNames);
			}
		}
	}

	private void OnSendProgress()
	{
		if (_sendLine != null)
		{
			if (_chatWith != null && FriendFiles.Sending.TryGetValue(_chatWith, out var value))
			{
				_sendLine.Text = string.Format(Loc.T("Отправляю файл… {0}%"), value);
				_sendLine.Visibility = Visibility.Visible;
			}
			else
			{
				_sendLine.Visibility = Visibility.Collapsed;
			}
		}
	}

	private async void SendInput()
	{
		string text = _input?.Text?.Trim();
		if (string.IsNullOrEmpty(text) || _chatWith == null)
		{
			return;
		}
		string who = _chatWith;
		_input.Text = "";
		string text2 = await Friends.Send(who, text);
		if (text2 != null)
		{
			Toast(text2);
			if (Friends.Same(_chatWith, who) && _input != null)
			{
				_input.Text = ((_input.Text.Length == 0) ? text : (text + " " + _input.Text));
				_input.CaretIndex = _input.Text.Length;
			}
			else
			{
				Drafts[who.ToLowerInvariant()] = text;
			}
		}
	}

	private void OnMessage(FriendMsg m)
	{
		if (_msgs != null && _chatWith != null && Friends.Same(m.Mine ? m.To : m.From, _chatWith))
		{
			if (_msgs.Children.Count == 1 && _msgs.Children[0] is TextBlock)
			{
				_msgs.Children.Clear();
			}
			FrameworkElement frameworkElement = MsgEl(m);
			frameworkElement.Opacity = 0.0;
			frameworkElement.RenderTransform = new TranslateTransform(0.0, 10.0);
			_msgs.Children.Add(frameworkElement);
			frameworkElement.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(200L)));
			((TranslateTransform)frameworkElement.RenderTransform).BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(240L))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
			_msgScroll.ScrollToBottom();
			if (!m.Mine)
			{
				Friends.MarkRead(m.From);
			}
		}
	}

	private FrameworkElement MsgEl(FriendMsg m)
	{
		FrameworkElement e = Bubble(m);
		e.Tag = m;
		e.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs a)
		{
			a.Handled = true;
			ContextMenu contextMenu = new ContextMenu
			{
				PlacementTarget = e,
				Placement = PlacementMode.MousePoint
			};
			if (m.Kind == "msg" && !string.IsNullOrEmpty(m.Text))
			{
				MenuItem menuItem = new MenuItem
				{
					Header = "Копировать"
				};
				menuItem.Click += delegate
				{
					Hub.Clipboard.SetText(m.Text);
				};
				contextMenu.Items.Add(menuItem);
			}
			MenuItem menuItem2 = new MenuItem
			{
				Header = ((m.Kind == "file" && m.Mine) ? "Удалить у всех (и сам файл)" : "Удалить у всех")
			};
			menuItem2.Click += async delegate
			{
				if (m.Id == 0L)
				{
					Toast("Сообщение ещё отправляется");
				}
				else
				{
					e.IsEnabled = false;
					e.Opacity = 0.4;
					string text = await Friends.Unsend(m);
					if (text != null)
					{
						e.IsEnabled = true;
						e.Opacity = 1.0;
						Toast(text);
					}
				}
			};
			contextMenu.Items.Add(menuItem2);
			contextMenu.IsOpen = true;
		};
		return e;
	}

	private void OnUnsent(long id)
	{
		if (_msgs == null || id == 0L)
		{
			return;
		}
		foreach (FrameworkElement el in (from x in _msgs.Children.OfType<FrameworkElement>()
			where x.Tag is FriendMsg friendMsg && friendMsg.Id == id
			select x).ToList())
		{
			DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(180L));
			doubleAnimation.Completed += delegate
			{
				_msgs.Children.Remove(el);
				if (_msgs.Children.Count == 0)
				{
					_msgs.Children.Add(Faint("Здесь пока пусто. Напишите что-нибудь"));
				}
			};
			el.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		}
	}

	private FrameworkElement Bubble(FriendMsg m)
	{
		Border border = new Border
		{
			CornerRadius = new CornerRadius(14.0),
			Padding = new Thickness(11.0, 7.0, 11.0, 7.0),
			Margin = new Thickness(m.Mine ? 40 : 0, 3.0, (!m.Mine) ? 40 : 0, 3.0),
			HorizontalAlignment = (m.Mine ? HorizontalAlignment.Right : HorizontalAlignment.Left)
		};
		StackPanel stackPanel = new StackPanel();
		if (m.Kind == "file")
		{
			return FileBubble(m, border);
		}
		string text = ((m.Kind == "invite") ? ("\ud83c\udfae  " + string.Format(Loc.T(m.Mine ? "Вы позвали в {0}" : "Зовёт в {0}"), string.IsNullOrEmpty(m.Game) ? Loc.T("игру") : m.Game)) : Loc.Raw(m.Text));
		TextBlock textBlock = new TextBlock
		{
			Text = text,
			TextWrapping = TextWrapping.Wrap,
			FontSize = 13.0,
			FontFamily = (FontFamily)_owner.FindResource("UiFont")
		};
		if (m.Mine)
		{
			border.SetResourceReference(Border.BackgroundProperty, "InvBgBrush");
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "InvFgBrush");
		}
		else
		{
			border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		}
		if (m.Kind == "invite")
		{
			textBlock.FontWeight = FontWeights.SemiBold;
		}
		stackPanel.Children.Add(textBlock);
		TextBlock textBlock2 = new TextBlock
		{
			Text = DateTimeOffset.FromUnixTimeMilliseconds(m.At).ToLocalTime().ToString("HH:mm"),
			FontSize = 9.5,
			Opacity = 0.55,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
		};
		textBlock2.SetResourceReference(TextBlock.ForegroundProperty, m.Mine ? "InvFgBrush" : "FgBrush");
		stackPanel.Children.Add(textBlock2);
		if (m.Kind == "invite" && !m.Mine && m.App > 0)
		{
			Button button = Ui.Primary(_owner, "Иду", delegate
			{
				Friends.Send(m.From, "Иду \ud83d\udc4d");
				ScreenTools.Open("steam://rungameid/" + m.App);
			});
			button.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
			button.HorizontalAlignment = HorizontalAlignment.Left;
			stackPanel.Children.Add(button);
		}
		border.Child = stackPanel;
		return border;
	}

	private FrameworkElement FileBubble(FriendMsg m, Border b)
	{
		StackPanel stackPanel = new StackPanel
		{
			MinWidth = 180.0
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		TextBlock textBlock = new TextBlock
		{
			Text = "\ue8a5",
			FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 20.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		};
		StackPanel stackPanel3 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			MaxWidth = 210.0
		};
		TextBlock textBlock2 = new TextBlock
		{
			Text = ((m.Files.Count == 1) ? m.Files[0].name : Loc.Count(m.Files.Count, "файл", "файла", "файлов", "file")),
			FontSize = 13.0,
			FontWeight = FontWeights.SemiBold,
			TextTrimming = TextTrimming.CharacterEllipsis,
			FontFamily = (FontFamily)_owner.FindResource("UiFont")
		};
		TextBlock textBlock3 = new TextBlock
		{
			Text = Fmt.Size(m.Files.Sum(((string name, long size) f) => f.size)),
			FontSize = 11.0,
			Opacity = 0.65,
			FontFamily = (FontFamily)_owner.FindResource("UiFont")
		};
		stackPanel3.Children.Add(textBlock2);
		stackPanel3.Children.Add(textBlock3);
		stackPanel2.Children.Add(textBlock);
		stackPanel2.Children.Add(stackPanel3);
		stackPanel.Children.Add(stackPanel2);
		string fg = (m.Mine ? "InvFgBrush" : "FgBrush");
		if (m.Mine)
		{
			b.SetResourceReference(Border.BackgroundProperty, "InvBgBrush");
		}
		else
		{
			b.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		}
		TextBlock[] array = new TextBlock[3] { textBlock, textBlock2, textBlock3 };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].SetResourceReference(TextBlock.ForegroundProperty, fg);
		}
		if (!m.Mine)
		{
			bool flag = m.Exp > 0 && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() > m.Exp;
			string saved = FriendFiles.Saved(m);
			if (saved != null)
			{
				Button button = Ui.Primary(_owner, "Открыть", delegate
				{
					FriendFiles.Reveal(saved);
				});
				button.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
				button.HorizontalAlignment = HorizontalAlignment.Left;
				stackPanel.Children.Add(button);
			}
			else if (flag)
			{
				stackPanel.Children.Add(new TextBlock
				{
					Text = "Файл удалён: прошли сутки",
					FontSize = 11.0,
					Opacity = 0.6,
					Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
				}.Also(delegate(TextBlock t)
				{
					t.SetResourceReference(TextBlock.ForegroundProperty, fg);
				}));
			}
			else
			{
				Button get = null;
				string ready = null;
				get = Ui.Primary(_owner, "Скачать", async delegate
				{
					if (ready != null)
					{
						FriendFiles.Reveal(ready);
					}
					else
					{
						get.IsEnabled = false;
						var (text, text2) = await FriendFiles.Save(m, new Progress<int>(delegate(int p)
						{
							get.Content = p + "%";
						}));
						if (text2 != null)
						{
							get.Content = "Скачать";
							get.IsEnabled = true;
							Toast(text2);
						}
						else
						{
							get.Content = "Открыть";
							get.IsEnabled = true;
							ready = text;
							FriendFiles.Reveal(text);
						}
					}
				});
				get.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
				get.HorizontalAlignment = HorizontalAlignment.Left;
				stackPanel.Children.Add(get);
			}
		}
		TextBlock textBlock4 = new TextBlock
		{
			Text = DateTimeOffset.FromUnixTimeMilliseconds(m.At).ToLocalTime().ToString("HH:mm"),
			FontSize = 9.5,
			Opacity = 0.55,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
		};
		textBlock4.SetResourceReference(TextBlock.ForegroundProperty, fg);
		stackPanel.Children.Add(textBlock4);
		b.Child = stackPanel;
		return b;
	}

	private void BuildBelow()
	{
		TextBox addBox = _addBox;
		string text = _addMsg?.Text;
		bool flag = addBox?.IsKeyboardFocused ?? false;
		int val = addBox?.CaretIndex ?? 0;
		bool num = addBox != null && _addFor == Friends.HasProfile;
		_addBox = null;
		_addMsg = null;
		BuildBelowCore();
		_addFor = Friends.HasProfile;
		if (!num || _addBox == null)
		{
			return;
		}
		_addBox.Text = addBox.Text;
		_addBox.CaretIndex = Math.Min(val, _addBox.Text.Length);
		if (!string.IsNullOrEmpty(text) && _addMsg != null)
		{
			_addMsg.Text = text;
		}
		if (flag)
		{
			TextBox b = _addBox;
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				b.Focus();
			}, DispatcherPriority.Input);
		}
	}

	private void BuildBelowCore()
	{
		_below.Children.Clear();
		if (Friends.NeedAgree)
		{
			BuildAgree();
			return;
		}
		if (!Friends.HasProfile)
		{
			BuildCreate();
			return;
		}
		_agree = false;
		if (_compact)
		{
			BuildBelowCompact();
			return;
		}
		Section("\ue8fa", "ДОБАВИТЬ ДРУГА");
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBox box = new TextBox
		{
			Tag = "Логин друга",
			MaxLength = 16
		};
		Button add = Ui.Primary(_owner, "Добавить", delegate
		{
		});
		add.Margin = new Thickness(10.0, 0.0, 0.0, 0.0);
		TextBlock msg = Faint("");
		msg.Margin = new Thickness(4.0, 0.0, 0.0, 10.0);
		_addBox = box;
		_addMsg = msg;
		add.Click += delegate
		{
			DoAdd();
		};
		box.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				DoAdd();
			}
		};
		grid.Children.Add(box);
		Grid.SetColumn(add, 1);
		grid.Children.Add(add);
		_below.Children.Add(grid);
		_below.Children.Add(msg);
		TextBlock textBlock = Faint(string.Format(Loc.T("Ваш логин: {0}. Скажите его другу, чтобы он добавил вас"), Friends.Me));
		textBlock.Margin = new Thickness(4.0, 0.0, 0.0, 18.0);
		_below.Children.Add(textBlock);
		Section("\ue715", "ВХОДЯЩИЕ ЗАЯВКИ");
		if (Friends.Incoming.Count == 0)
		{
			_below.Children.Add(Faint("Новых заявок нет").Also(delegate(TextBlock t)
			{
				t.Margin = new Thickness(4.0, 0.0, 0.0, 18.0);
			}));
		}
		foreach (var item in Friends.Incoming)
		{
			var (login2, ava) = item;
			_below.Children.Add(RequestRow(login2, ava, ("Принять", true, () => Friends.Accept(login2)), ("Отклонить", false, () => Friends.Decline(login2))));
		}
		if (Friends.Incoming.Count > 0)
		{
			_below.Children.Add(new Border
			{
				Height = 12.0
			});
		}
		Section("\ue724", "ИСХОДЯЩИЕ ЗАЯВКИ");
		if (Friends.Outgoing.Count == 0)
		{
			_below.Children.Add(Faint("Вы ещё не отправляли заявок").Also(delegate(TextBlock t)
			{
				t.Margin = new Thickness(4.0, 0.0, 0.0, 18.0);
			}));
		}
		foreach (var item2 in Friends.Outgoing)
		{
			var (login, ava2) = item2;
			_below.Children.Add(RequestRow(login, ava2, ("Отменить", false, () => Friends.Cancel(login))));
		}
		if (Friends.Outgoing.Count > 0)
		{
			_below.Children.Add(new Border
			{
				Height = 12.0
			});
		}
		Section("\ue77b", "ПРОФИЛЬ");
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
		wrapPanel.Children.Add(Ui.Chip(_owner, "Сменить аватарку", delegate
		{
			PickAvatar();
		}));
		if (Friends.MyAva > 0)
		{
			wrapPanel.Children.Add(Ui.Chip(_owner, "Убрать аватарку", async delegate
			{
				string text3 = await Friends.RemoveAvatar();
				if (text3 != null)
				{
					Toast(text3);
				}
			}));
		}
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0),
			Visibility = ((!_profileMore) ? Visibility.Collapsed : Visibility.Visible)
		};
		stackPanel.Children.Add(wrapPanel);
		Switch("Невидимка: друзья не видят, что я в сети", Friends.Invisible, delegate(bool v)
		{
			Friends.SetInvisible(v);
		});
		Switch("Показывать друзьям, во что я играю", Settings.Current.FriendsShareGame, delegate(bool v)
		{
			Settings.Current.FriendsShareGame = v;
			Settings.SaveQuiet();
		});
		Switch("Сообщать, когда друг зашёл в игру", Settings.Current.FriendsGameAlerts, delegate(bool v)
		{
			Settings.Current.FriendsGameAlerts = v;
			Settings.SaveQuiet();
		});
		TextBlock textBlock2 = Faint("Друзья видят только ваш логин, аватарку и название игры, в которую вы играете. Сообщения хранятся на сервере Visual Winda, последние 300 на каждого друга.");
		textBlock2.TextWrapping = TextWrapping.Wrap;
		textBlock2.Margin = new Thickness(4.0, 8.0, 0.0, 8.0);
		_below.Children.Add(textBlock2);
		TextBlock codeMsg = Faint("Переустановите Windows или смените компьютер — войдёте по логину и этому коду. Никому его не показывайте: с ним можно войти в ваш профиль");
		codeMsg.Margin = new Thickness(4.0, 2.0, 0.0, 12.0);
		Button button = Ui.Chip(_owner, "Скопировать код для входа", delegate
		{
			try
			{
				DataObject dataObject = new DataObject();
				dataObject.SetText(Settings.Current.FriendsToken);
				dataObject.SetData("ExcludeClipboardContentFromMonitorProcessing", new byte[1] { 1 });
				Clipboard.SetDataObject(dataObject, copy: true);
				codeMsg.Text = "Код скопирован. Сохраните его там, где не потеряете, например в избранном Telegram";
			}
			catch
			{
				codeMsg.Text = "Буфер занят другой программой, нажмите ещё раз";
			}
		});
		button.HorizontalAlignment = HorizontalAlignment.Left;
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(codeMsg);
		if (!Friends.Connected && (Friends.AuthLost || Friends.OfflineFor > 20.0))
		{
			Button button2 = Ui.Chip(_owner, "Выйти из профиля на этом компьютере", delegate
			{
				if (MessageBox.Show(Window.GetWindow(this), string.Format(Loc.T("Выйти из профиля {0}? Вернуться можно будет по логину и коду для входа, скопируйте его заранее."), Friends.Me), Loc.T("Сообщество"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
				{
					Friends.SignOut();
				}
			});
			button2.HorizontalAlignment = HorizontalAlignment.Left;
			button2.Margin = new Thickness(0.0, 0.0, 0.0, 10.0);
			stackPanel.Children.Add(button2);
		}
		Button button3 = Ui.Chip(_owner, "Удалить профиль", async delegate
		{
			if (MessageBox.Show(Window.GetWindow(this), string.Format(Loc.T("Удалить профиль {0}? Пропадут друзья и вся переписка, логин освободится."), Friends.Me), Loc.T("Сообщество"), MessageBoxButton.YesNo, MessageBoxImage.Exclamation) == MessageBoxResult.Yes)
			{
				string text2 = await Friends.DeleteProfile();
				if (text2 != null)
				{
					Toast(text2);
				}
			}
		}, "FgDimBrush");
		button3.HorizontalAlignment = HorizontalAlignment.Left;
		stackPanel.Children.Add(button3);
		_below.Children.Add(MoreCard(stackPanel));
		async void DoAdd()
		{
			string login3 = box.Text.Trim();
			if (login3.Length != 0)
			{
				add.IsEnabled = false;
				string text = await Friends.Add(login3);
				add.IsEnabled = true;
				(_addMsg ?? msg).Text = text ?? string.Format(Loc.T("✈ Приглашение улетело к {0}! Как только примет, станет другом на орбите"), login3);
				if (text == null)
				{
					box.Text = "";
					if (_addBox != null)
					{
						_addBox.Text = "";
					}
				}
			}
		}
	}

	private Border MoreCard(StackPanel body)
	{
		bool flag = body.Visibility == Visibility.Visible;
		TextBlock arrow = new TextBlock
		{
			Text = (flag ? "\ue70e" : "\ue70d"),
			Style = (Style)_owner.FindResource("Icon"),
			FontSize = 11.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		};
		arrow.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Background = Brushes.Transparent,
			Cursor = Cursors.Hand
		};
		stackPanel.Children.Add(arrow);
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Ещё",
			Style = (Style)_owner.FindResource("T"),
			FontSize = 14.5,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Аватарка, код для входа, удалить профиль",
			Style = (Style)_owner.FindResource("TFaint"),
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10.0, 1.0, 0.0, 0.0)
		});
		stackPanel.MouseLeftButtonUp += delegate
		{
			_profileMore = body.Visibility != Visibility.Visible;
			body.Visibility = ((!_profileMore) ? Visibility.Collapsed : Visibility.Visible);
			arrow.Text = (_profileMore ? "\ue70e" : "\ue70d");
		};
		StackPanel stackPanel2 = new StackPanel();
		stackPanel2.Children.Add(stackPanel);
		stackPanel2.Children.Add(body);
		return new Border
		{
			Style = (Style)_owner.FindResource("Card"),
			Padding = new Thickness(18.0, 14.0, 18.0, 14.0),
			Margin = new Thickness(0.0, 4.0, 0.0, 12.0),
			Child = stackPanel2
		};
	}

	private void BuildBelowCompact()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBox box = new TextBox
		{
			Tag = "Добавить друга по логину",
			MaxLength = 16
		};
		Button add = Ui.Primary(_owner, "Добавить", delegate
		{
		});
		add.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
		Button button = Ui.Chip(_owner, "Профиль", delegate
		{
			Hub.Island.OpenSettings("friends");
		});
		button.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
		TextBlock msg = Faint(string.Format(Loc.T("Ваш логин: {0}"), Friends.Me));
		msg.Margin = new Thickness(4.0, 4.0, 0.0, 6.0);
		_addBox = box;
		_addMsg = msg;
		add.Click += delegate
		{
			DoAdd();
		};
		box.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				DoAdd();
			}
		};
		grid.Children.Add(box);
		Grid.SetColumn(add, 1);
		grid.Children.Add(add);
		Grid.SetColumn(button, 2);
		grid.Children.Add(button);
		_below.Children.Add(grid);
		_below.Children.Add(msg);
		async void DoAdd()
		{
			string login = box.Text.Trim();
			if (login.Length != 0)
			{
				add.IsEnabled = false;
				string text = await Friends.Add(login);
				add.IsEnabled = true;
				(_addMsg ?? msg).Text = text ?? string.Format(Loc.T("✈ Приглашение улетело к {0}!"), login);
				if (text == null)
				{
					box.Text = "";
					if (_addBox != null)
					{
						_addBox.Text = "";
					}
				}
			}
		}
	}

	private static void SetReg(string text, bool err = false, string hint = null)
	{
		_regText = text ?? "";
		_regErr = err;
		_regHint = hint;
		FriendsView.RegState?.Invoke();
	}

	private void OnStep(string text)
	{
		SetReg(text);
	}

	private static async void DoRegister(string raw, string code)
	{
		if (Friends.Registering)
		{
			return;
		}
		string login = Friends.CleanLogin(raw);
		string hint;
		string text = Friends.CheckLogin(login, out hint);
		if (text != null)
		{
			SetReg(text, err: true, (code == null) ? hint : null);
			return;
		}
		SetReg(Loc.T((code == null) ? "Создаю…" : "Вхожу…"));
		string text2 = ((code != null) ? (await Friends.SignIn(login, code)) : (await Friends.Register(login)));
		SetReg(text2, text2 != null);
		if (text2 != null)
		{
			return;
		}
		_regDraft = "";
		_codeDraft = "";
		_signIn = false;
		foreach (WeakReference<FriendsView> item in _views.ToList())
		{
			if (item.TryGetTarget(out var target) && target._hooked)
			{
				target.Rebuild();
			}
		}
	}

	private void BuildAgree()
	{
		Section("\ue716", "ПОДТВЕРДИТЕ СОГЛАСИЕ");
		TextBlock textBlock = T(string.Format(Loc.T("Профиль {0}, друзья и переписка на месте. Чтобы пользоваться «Сообществом» дальше, один раз подтвердите согласие на обработку данных профиля"), Friends.Me), 13.0, FontWeights.Normal, "FgDimBrush");
		textBlock.TextWrapping = TextWrapping.Wrap;
		textBlock.Margin = new Thickness(4.0, 0.0, 0.0, 10.0);
		_below.Children.Add(textBlock);
		Button go = null;
		CheckBox ok = new CheckBox
		{
			Style = (Style)_owner.FindResource("Switch"),
			Content = "Даю согласие на обработку данных моего профиля",
			IsChecked = _agree,
			Margin = new Thickness(4.0, 0.0, 0.0, 4.0)
		};
		ok.Click += delegate
		{
			_agree = ok.IsChecked.GetValueOrDefault();
			go.IsEnabled = _agree;
			go.Opacity = (_agree ? 1.0 : 0.45);
		};
		_below.Children.Add(ok);
		TextBlock textBlock2 = LawLinks.Row(null, (Loc.T("Текст согласия"), "soglasie-profil"), (Loc.T("Какие данные мы храним"), "privacy"));
		textBlock2.Margin = new Thickness(4.0, 0.0, 0.0, 12.0);
		_below.Children.Add(textBlock2);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(4.0, 0.0, 0.0, 8.0)
		};
		go = Ui.Primary(_owner, "Продолжить", delegate
		{
			if (_agree)
			{
				Friends.Agree();
			}
		});
		go.IsEnabled = _agree;
		go.Opacity = (_agree ? 1.0 : 0.45);
		go.VerticalAlignment = VerticalAlignment.Center;
		go.Margin = new Thickness(0.0, 0.0, 10.0, 0.0);
		wrapPanel.Children.Add(go);
		Button button = Ui.Chip(_owner, "Удалить профиль", async delegate
		{
			if (MessageBox.Show(Window.GetWindow(this), string.Format(Loc.T("Удалить профиль {0}? Пропадут друзья и вся переписка, логин освободится."), Friends.Me), Loc.T("Сообщество"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
			{
				string text = await Friends.DeleteWithoutAgree();
				if (text != null)
				{
					Toast(text);
				}
			}
		}, "FgDimBrush");
		button.VerticalAlignment = VerticalAlignment.Center;
		wrapPanel.Children.Add(button);
		_below.Children.Add(wrapPanel);
	}

	private void BuildCreate()
	{
		Section("\ue77b", _signIn ? "ВОЙТИ В СВОЙ ПРОФИЛЬ" : "СОЗДАТЬ ПРОФИЛЬ");
		TextBlock textBlock = T(_signIn ? "Введите свой логин и код для входа. Код копируется кнопкой «Скопировать код для входа» в настройках «Сообщества» на том компьютере, где профиль уже есть" : "Придумайте логин английскими буквами. По нему друзья найдут вас и добавят к себе на орбиту", 13.0, FontWeights.Normal, "FgDimBrush");
		textBlock.TextWrapping = TextWrapping.Wrap;
		textBlock.Margin = new Thickness(4.0, 0.0, 0.0, 10.0);
		_below.Children.Add(textBlock);
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBox box = new TextBox
		{
			Tag = "Логин: английские буквы и цифры, от 3 до 16 знаков",
			MaxLength = 80,
			Text = _regDraft
		};
		Button btn = Ui.Primary(_owner, _signIn ? "Войти" : "Создать", delegate
		{
		});
		btn.Margin = new Thickness(10.0, 0.0, 0.0, 0.0);
		TextBlock msg = T("", 13.5, FontWeights.SemiBold, "FgBrush");
		msg.Margin = new Thickness(4.0, 2.0, 0.0, 8.0);
		msg.TextWrapping = TextWrapping.Wrap;
		Button use = Ui.Chip(_owner, "", delegate
		{
			if (_regHint != null)
			{
				box.Text = _regHint;
				SetReg("");
				box.Focus();
				box.CaretIndex = box.Text.Length;
			}
		});
		use.HorizontalAlignment = HorizontalAlignment.Left;
		use.Margin = new Thickness(4.0, 0.0, 0.0, 8.0);
		TextBox codeBox = null;
		_addBox = box;
		if (_regHook != null)
		{
			RegState -= _regHook;
		}
		_regHook = delegate
		{
			base.Dispatcher.BeginInvoke(new Action(Show));
		};
		RegState += _regHook;
		base.Unloaded -= DropReg;
		base.Unloaded += DropReg;
		btn.Click += delegate
		{
			Go();
		};
		box.TextChanged += delegate
		{
			_regDraft = box.Text;
			if (_regErr)
			{
				SetReg("");
			}
		};
		box.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return && !e.IsRepeat)
			{
				e.Handled = true;
				Go();
			}
		};
		grid.Children.Add(box);
		Grid.SetColumn(btn, 1);
		grid.Children.Add(btn);
		_below.Children.Add(grid);
		if (_signIn)
		{
			codeBox = new TextBox
			{
				Tag = "Код для входа",
				Text = _codeDraft,
				MaxLength = 200,
				Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
			};
			codeBox.TextChanged += delegate
			{
				_codeDraft = codeBox.Text;
				if (_regErr)
				{
					SetReg("");
				}
			};
			codeBox.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.Key == Key.Return && !e.IsRepeat)
				{
					e.Handled = true;
					Go();
				}
			};
			_below.Children.Add(codeBox);
		}
		_below.Children.Add(msg);
		_below.Children.Add(use);
		CheckBox ok = new CheckBox
		{
			Style = (Style)_owner.FindResource("Switch"),
			Content = "Даю согласие на обработку данных моего профиля",
			IsChecked = _agree,
			Margin = new Thickness(4.0, 0.0, 0.0, 4.0)
		};
		ok.Click += delegate
		{
			_agree = ok.IsChecked.GetValueOrDefault();
			if (_agree && _regErr)
			{
				SetReg("");
			}
		};
		_below.Children.Add(ok);
		TextBlock textBlock2 = LawLinks.Row(null, (Loc.T("Текст согласия"), "soglasie-profil"), (Loc.T("Какие данные мы храним"), "privacy"));
		textBlock2.Margin = new Thickness(4.0, 0.0, 0.0, 10.0);
		_below.Children.Add(textBlock2);
		Button button = Ui.Chip(_owner, _signIn ? "Создать новый профиль" : "У меня уже есть профиль", delegate
		{
			if (!Friends.Registering)
			{
				_signIn = !_signIn;
				SetReg("");
				Rebuild();
			}
		});
		button.HorizontalAlignment = HorizontalAlignment.Left;
		button.Margin = new Thickness(4.0, 0.0, 0.0, 6.0);
		_below.Children.Add(button);
		TextBlock textBlock3 = Faint(_compact ? "Друзья увидят только ваш логин, аватарку и во что вы играете" : "Пока вы не создали профиль, эта функция ничего никуда не отправляет. Друзья будут видеть только ваш логин, аватарку и название игры, в которую вы играете.");
		textBlock3.TextWrapping = TextWrapping.Wrap;
		textBlock3.Margin = new Thickness(4.0, 4.0, 0.0, 8.0);
		_below.Children.Add(textBlock3);
		Show();
		void Go()
		{
			if (!Friends.Registering)
			{
				if (!_agree)
				{
					SetReg(Loc.T(_signIn ? "Включите согласие ниже: без него в профиль не войти" : "Включите согласие ниже: без него профиль не создать"), err: true);
				}
				else
				{
					DoRegister(box.Text, (!_signIn) ? null : (codeBox?.Text ?? ""));
				}
			}
		}
		void Show()
		{
			bool registering = Friends.Registering;
			btn.IsEnabled = !registering;
			box.IsReadOnly = registering;
			if (codeBox != null)
			{
				codeBox.IsReadOnly = registering;
			}
			msg.Text = _regText;
			msg.Visibility = ((_regText.Length <= 0) ? Visibility.Collapsed : Visibility.Visible);
			if (_regErr)
			{
				msg.Foreground = Warn;
			}
			else
			{
				msg.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
			}
			use.Content = ((_regHint == null) ? "" : (Loc.T("Взять") + " " + _regHint));
			use.Visibility = ((_regHint == null) ? Visibility.Collapsed : Visibility.Visible);
		}
	}

	private void DropReg(object s, RoutedEventArgs e)
	{
		if (_regHook != null && !base.IsLoaded)
		{
			RegState -= _regHook;
			_regHook = null;
		}
	}

	private FrameworkElement RequestRow(string login, int ava, params (string text, bool primary, Func<Task<string>> act)[] buttons)
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.Children.Add(AvatarCircle(login, ava, 32.0, big: false));
		TextBlock textBlock = T(login, 13.0, FontWeights.SemiBold, "FgBrush");
		textBlock.Margin = new Thickness(10.0, 0.0, 0.0, 0.0);
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		for (int i = 0; i < buttons.Length; i++)
		{
			(string, bool, Func<Task<string>>) tuple = buttons[i];
			string item = tuple.Item1;
			bool item2 = tuple.Item2;
			Func<Task<string>> act = tuple.Item3;
			RoutedEventHandler click = async delegate(object s, RoutedEventArgs e)
			{
				((Button)s).IsEnabled = false;
				string text = await act();
				if (text != null)
				{
					Toast(text);
					((Button)s).IsEnabled = true;
				}
			};
			stackPanel.Children.Add(item2 ? Ui.Primary(_owner, item, click) : Ui.Chip(_owner, item, click));
		}
		Grid.SetColumn(stackPanel, 2);
		grid.Children.Add(stackPanel);
		return grid;
	}

	private void Section(string icon, string title)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
		};
		TextBlock textBlock = new TextBlock
		{
			Text = icon,
			FontFamily = (FontFamily)_owner.FindResource("IconFont"),
			FontSize = 13.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
		stackPanel.Children.Add(textBlock);
		TextBlock textBlock2 = T(title, 11.5, FontWeights.Bold, "AccentBrush");
		textBlock2.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
		stackPanel.Children.Add(textBlock2);
		_below.Children.Add(stackPanel);
	}

	private void Switch(string text, bool value, Action<bool> set)
	{
		CheckBox cb = new CheckBox
		{
			Style = (Style)_owner.FindResource("Switch"),
			Content = text,
			IsChecked = value,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		cb.Click += delegate
		{
			set(cb.IsChecked.GetValueOrDefault());
		};
		_below.Children.Add(cb);
	}

	private async void PickAvatar()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Filter = Loc.T("Картинки") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp",
			Title = Loc.T("Аватарка")
		};
		if (openFileDialog.ShowDialog(Window.GetWindow(this)).GetValueOrDefault())
		{
			string text = await Friends.UploadAvatar(openFileDialog.FileName);
			if (text != null)
			{
				Toast(text);
			}
		}
	}

	private Button IconBtn(string glyph, string tip, Action click)
	{
		Button button = new Button();
		button.Style = (Style)_owner.FindResource("Ghost");
		button.ToolTip = tip;
		button.Width = 34.0;
		button.Height = 34.0;
		button.Padding = new Thickness(0.0);
		button.Content = new TextBlock
		{
			Text = glyph,
			FontFamily = (FontFamily)_owner.FindResource("IconFont"),
			FontSize = 13.0
		}.Also(delegate(TextBlock t)
		{
			t.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		});
		button.Click += delegate
		{
			click();
		};
		return button;
	}

	private bool ShowNote(string text)
	{
		if (_chatWith == null || !base.IsVisible || _noteLine == null || _chat.ActualWidth < 100.0)
		{
			return false;
		}
		_noteLine.Text = text;
		_noteLine.Visibility = Visibility.Visible;
		if (_noteTimer == null)
		{
			_noteTimer = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(6L)
			};
			_noteTimer.Tick += delegate
			{
				_noteTimer.Stop();
				if (_noteLine != null)
				{
					_noteLine.Visibility = Visibility.Collapsed;
				}
			};
		}
		_noteTimer.Stop();
		_noteTimer.Start();
		return true;
	}

	public static bool Notice(string text)
	{
		FriendsView target;
		return _views.Any((WeakReference<FriendsView> w) => w.TryGetTarget(out target) && target.ShowNote(text));
	}

	public static bool PageNote(string text)
	{
		if (Notice(text))
		{
			return true;
		}
		if (!SettingsWindow.IsShown)
		{
			IslandWindow island = Hub.Island;
			if (island == null || !island.IsActive)
			{
				return false;
			}
		}
		foreach (WeakReference<FriendsView> view in _views)
		{
			if (view.TryGetTarget(out var target) && target.IsVisible && target._addMsg != null)
			{
				target._addMsg.Text = text;
				return true;
			}
		}
		return false;
	}

	private void Toast(string text)
	{
		if (!PageNote(text))
		{
			Hub.Island?.ShowActivity("\ue783", "#FF9F0A", "Сообщество", text, null, 3.5, force: true);
		}
	}

	private TextBlock Faint(string text)
	{
		return T(text, 12.0, FontWeights.Normal, "FgFaintBrush").Also(delegate(TextBlock t)
		{
			t.TextWrapping = TextWrapping.Wrap;
		});
	}

	private TextBlock T(string text, double size, FontWeight w, string brush)
	{
		TextBlock textBlock = new TextBlock();
		textBlock.Text = text;
		textBlock.FontSize = size;
		textBlock.FontWeight = w;
		textBlock.FontFamily = (FontFamily)_owner.FindResource("UiFont");
		textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, brush);
		return textBlock;
	}

	private Color Accent()
	{
		return (_owner.TryFindResource("AccentBrush") as SolidColorBrush)?.Color ?? Color.FromRgb(124, 131, byte.MaxValue);
	}

	public static FrameworkElement AvatarCircle(string login, int ava, double size, bool big)
	{
		Border border = new Border
		{
			Width = size,
			Height = size,
			CornerRadius = new CornerRadius(size / 2.0),
			ClipToBounds = true
		};
		ImageSource imageSource = Friends.AvatarOf(login, ava);
		if (imageSource != null)
		{
			border.Background = new ImageBrush(imageSource)
			{
				Stretch = Stretch.UniformToFill
			};
		}
		else
		{
			(Color, Color) tuple = Colors2(login);
			Color item = tuple.Item1;
			Color item2 = tuple.Item2;
			border.Background = new LinearGradientBrush(item, item2, 45.0);
			border.Child = new TextBlock
			{
				Text = (string.IsNullOrEmpty(login) ? "?" : login.Substring(0, 1).ToUpperInvariant()),
				Foreground = Brushes.White,
				FontSize = size * 0.4,
				FontWeight = FontWeights.SemiBold,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
		}
		border.BorderThickness = new Thickness(big ? 2.0 : 1.5);
		border.BorderBrush = new SolidColorBrush(Color.FromArgb((byte)(big ? 90 : 50), byte.MaxValue, byte.MaxValue, byte.MaxValue));
		if (big)
		{
			border.Effect = new DropShadowEffect
			{
				BlurRadius = 24.0,
				ShadowDepth = 0.0,
				Opacity = 0.5,
				Color = Color.FromRgb(124, 131, byte.MaxValue)
			};
		}
		return border;
	}

	private static (Color, Color) Colors2(string s)
	{
		int num = 0;
		string text = (s ?? "").ToLowerInvariant();
		foreach (char c in text)
		{
			num = num * 31 + c;
		}
		double num2 = Math.Abs(num % 360);
		return (Hsv(num2, 0.45, 0.62), Hsv((num2 + 40.0) % 360.0, 0.55, 0.42));
	}

	private static Color Hsv(double h, double s, double v)
	{
		double num = v * s;
		double num2 = num * (1.0 - Math.Abs(h / 60.0 % 2.0 - 1.0));
		double num3 = v - num;
		double num5;
		double num6;
		double num7;
		if (!(h < 60.0))
		{
			if (!(h < 120.0))
			{
				if (!(h < 180.0))
				{
					if (!(h < 240.0))
					{
						if (!(h < 300.0))
						{
							double num4 = num2;
							num5 = num4;
							num6 = 0.0;
							num7 = num;
						}
						else
						{
							double num4 = num;
							num5 = num4;
							num6 = 0.0;
							num7 = num2;
						}
					}
					else
					{
						double num4 = num2;
						double num8 = num;
						num5 = num8;
						num6 = num4;
						num7 = 0.0;
					}
				}
				else
				{
					double num8 = num;
					double num4 = num2;
					num5 = num4;
					num6 = num8;
					num7 = 0.0;
				}
			}
			else
			{
				double num4 = num;
				num5 = 0.0;
				num6 = num4;
				num7 = num2;
			}
		}
		else
		{
			double num4 = num2;
			num5 = 0.0;
			num6 = num4;
			num7 = num;
		}
		return Color.FromRgb((byte)((num7 + num3) * 255.0), (byte)((num6 + num3) * 255.0), (byte)((num5 + num3) * 255.0));
	}
}
