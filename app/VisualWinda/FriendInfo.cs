using System.Collections.Generic;

namespace VisualWinda;

public sealed class FriendInfo
{
	public string Login = "";

	public int Ava;

	public bool Online;

	public string Game;

	public int App;

	public long Since;

	public long Seen;

	public int Unread;

	public List<(string login, int ava)> FF = new List<(string, int)>();

	public List<GameRef> Games = new List<GameRef>();
}
