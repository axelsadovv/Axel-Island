using System;

namespace VisualWinda;

public static class Holiday
{
	public static bool Active
	{
		get
		{
			if (Perf.UserEco)
			{
				return false;
			}
			if (!Pro.Has)
			{
				return false;
			}
			string holidayMode = Settings.Current.HolidayMode;
			if (holidayMode == "always")
			{
				return true;
			}
			if (holidayMode == "off")
			{
				return false;
			}
			DateTime today = DateTime.Today;
			if (today.Month != 12)
			{
				if (today.Month == 1)
				{
					return today.Day <= 15;
				}
				return false;
			}
			return true;
		}
	}
}
