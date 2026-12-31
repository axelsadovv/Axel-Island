using System;
using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

public sealed class FriendsPage : UserControl, IIslandPage
{
	private readonly FriendsView _view;

	public string Title => "Сообщество";

	public Size PageSize
	{
		get
		{
			_view.Measure(new Size(760.0, double.PositiveInfinity));
			return new Size(760.0, Math.Max(300.0, _view.DesiredSize.Height + 60.0));
		}
	}

	public FriendsPage()
	{
		_view = new FriendsView(this, compact: true)
		{
			Margin = new Thickness(16.0, 0.0, 16.0, 12.0)
		};
		base.Content = _view;
		Friends.Changed += delegate
		{
			if (base.IsVisible)
			{
				Hub.Island?.RefreshSizeIfNeeded();
			}
		};
	}

	public void OnShown()
	{
	}

	public void OnHidden()
	{
	}
}
