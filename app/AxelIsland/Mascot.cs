using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AxelIsland;

public sealed class Mascot : Grid
{
	private readonly EyesControl _eyes;

	private readonly CharacterControl _char;

	public double PixelScale { get; }

	public bool IsCharacter
	{
		get
		{
			if (Settings.Current.Character != "eyes")
			{
				return Characters.Find(Settings.Current.Character) != null;
			}
			return false;
		}
	}

	public static bool None => Settings.Current.Character == "none";

	public double MascotWidth
	{
		get
		{
			if (!None)
			{
				if (!IsCharacter)
				{
					return _eyes.Width;
				}
				return _char.Width;
			}
			return 0.0;
		}
	}

	public bool Typing
	{
		set
		{
			_char.Typing = value;
			_eyes.Thinking(value);
		}
	}

	public Mascot()
		: this(2.0)
	{
	}

	public Mascot(double scale)
	{
		PixelScale = scale;
		_eyes = new EyesControl(9.0 * scale / 2.0, 11.0 * scale / 2.0)
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		_char = new CharacterControl(scale)
		{
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed
		};
		base.Children.Add(_eyes);
		base.Children.Add(_char);
		base.Background = Brushes.Transparent;
		Apply();
		Loaded += (_, _) =>
		{
			Settings.Changed += Apply;
			Apply();
		};
		Unloaded += (_, _) => Settings.Changed -= Apply;
	}

	private void Apply()
	{
		base.Visibility = (None ? Visibility.Collapsed : Visibility.Visible);
		bool isCharacter = IsCharacter;
		_eyes.Visibility = (isCharacter ? Visibility.Collapsed : Visibility.Visible);
		_char.Visibility = ((!isCharacter) ? Visibility.Collapsed : Visibility.Visible);
		if (isCharacter)
		{
			_char.Kind = Settings.Current.Character;
		}
	}

	public void Look(double dx, double dy)
	{
		_eyes.Look(dx, dy);
		_char.Look(dx);
	}

	public void Happy()
	{
		if (IsCharacter)
		{
			_char.Emote(Emotion.Happy, 1.3);
		}
		else
		{
			_eyes.Happy();
		}
	}

	public void Emote()
	{
		if (IsCharacter)
		{
			_char.EmoteRandom();
		}
		else
		{
			_eyes.Happy();
		}
	}

	public void Emote(Emotion e)
	{
		if (IsCharacter)
		{
			_char.Emote(e);
		}
		else
		{
			_eyes.Happy();
		}
	}

	public void Startle(bool on)
	{
		_eyes.Startled(on);
		if (on)
		{
			_char.Emote(Emotion.Surprise, 40.0);
		}
		else
		{
			_char.Emote(Emotion.None, 0.0);
		}
	}
}
