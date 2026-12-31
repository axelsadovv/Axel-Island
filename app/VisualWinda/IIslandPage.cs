using System.Windows;

namespace VisualWinda;

public interface IIslandPage
{
	string Title { get; }

	Size PageSize { get; }

	void OnShown();

	void OnHidden();
}
