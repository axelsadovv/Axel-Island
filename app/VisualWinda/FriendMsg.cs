using System;
using System.Collections.Generic;

namespace VisualWinda;

public sealed class FriendMsg
{
	public long Id;

	public string From = "";

	public string To = "";

	public string Kind = "msg";

	public string Text;

	public string Game;

	public int App;

	public long At;

	public string Drop;

	public string Key;

	public List<(string name, long size)> Files = new List<(string, long)>();

	public long Exp;

	public bool Mine => string.Equals(From, Friends.Me, StringComparison.OrdinalIgnoreCase);
}
