using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace VisualWinda;

public sealed class PetWidget : WidgetView
{
	private sealed class Ellipse3 : FrameworkElement
	{
		public Ellipse3()
		{
			base.Width = 90.0;
			base.Height = 12.0;
		}

		protected override void OnRender(DrawingContext dc)
		{
			dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(90, 0, 0, 0), Color.FromArgb(0, 0, 0, 0)), null, new Point(45.0, 6.0), 45.0, 6.0);
		}
	}

	private readonly CharacterControl _pet;

	private readonly Ellipse3 _shadow = new Ellipse3();

	private static readonly Random Rnd = new Random();

	private int _n;

	public PetWidget()
		: base(150.0, 150.0, card: false)
	{
		string kind = ((Characters.Find(Settings.Current.Character) != null) ? Settings.Current.Character : "cat");
		_pet = new CharacterControl(8.0)
		{
			Kind = kind,
			Cursor = Cursors.Hand,
			ToolTip = "Нажмите — питомец покажет эмоцию"
		};
		Grid grid = new Grid();
		_shadow.VerticalAlignment = VerticalAlignment.Bottom;
		_shadow.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
		grid.Children.Add(_shadow);
		grid.Children.Add(_pet);
		_pet.HorizontalAlignment = HorizontalAlignment.Center;
		_pet.VerticalAlignment = VerticalAlignment.Center;
		Child = grid;
		base.Background = Brushes.Transparent;
		_pet.MouseLeftButtonUp += delegate
		{
			_pet.EmoteRandom();
		};
		Settings.Changed += OnSettings;
	}

	private void OnSettings()
	{
		if (Characters.Find(Settings.Current.Character) != null)
		{
			_pet.Kind = Settings.Current.Character;
		}
	}

	public override void Detached()
	{
		Settings.Changed -= OnSettings;
	}

	public override void Tick()
	{
		_n++;
		int hour = DateTime.Now.Hour;
		if (hour >= 23 || hour < 7)
		{
			if (_n % 6 == 0)
			{
				_pet.Emote(Emotion.Sleep, 5.5);
			}
			return;
		}
		if (_n % 40 == 0)
		{
			_pet.Emote((new Emotion[4]
			{
				Emotion.Happy,
				Emotion.Love,
				Emotion.Cool,
				Emotion.Surprise
			})[Rnd.Next(4)]);
		}
		_pet.Typing = Hub.Claude != null && Hub.Claude.Working;
	}
}
