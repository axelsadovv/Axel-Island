using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace VisualWinda;

public sealed class NotesStore
{
	public ObservableCollection<Note> Items { get; } = new ObservableCollection<Note>();


	private static string FilePath => Path.Combine(Settings.Dir, "notes.json");

	public NotesStore()
	{
		try
		{
			foreach (Note item in SafeFile.Load<List<Note>>(FilePath) ?? new List<Note>())
			{
				Items.Add(item);
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public void Add(string text, string tab = "")
	{
		if (!string.IsNullOrWhiteSpace(text))
		{
			Items.Insert(0, new Note
			{
				Text = text.Trim(),
				Tab = (tab ?? "")
			});
			Save();
		}
	}

	public void Remove(Note n)
	{
		Items.Remove(n);
		Save();
	}

	public void Save()
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			SafeFile.Write(FilePath, JsonSerializer.Serialize(Items.ToList(), new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
