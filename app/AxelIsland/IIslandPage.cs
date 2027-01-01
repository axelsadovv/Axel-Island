using System.Windows;

namespace AxelIsland;

public interface IIslandPage
{
	string Title { get; }

	Size PageSize { get; }

	void OnShown();

	void OnHidden();
}
