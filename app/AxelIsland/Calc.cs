using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AxelIsland;

public static class Calc
{
	public static decimal? Eval(string text)
	{
		string s = Regex.Replace(text, "(?<![\\d.,])\\d{1,3}(?:\\s\\d{3})+(?!\\d)", (Match m) => Regex.Replace(m.Value, "\\s", ""));
		s = s.Replace(',', '.');
		int i = 0;
		try
		{
			decimal value = Sum();
			Skip();
			return (i == s.Length) ? new decimal?(value) : null;
		}
		catch (FormatException)
		{
			return null;
		}
		catch (OverflowException)
		{
			return null;
		}
		catch (DivideByZeroException)
		{
			return null;
		}
		bool Eat(char c)
		{
			Skip();
			if (i < s.Length && s[i] == c)
			{
				i++;
				return true;
			}
			return false;
		}
		decimal Factor(out bool percent)
		{
			percent = false;
			if (Eat('-'))
			{
				return -Factor(out percent);
			}
			if (Eat('+'))
			{
				return Factor(out percent);
			}
			decimal result;
			if (Eat('('))
			{
				result = Sum();
				if (!Eat(')'))
				{
					throw new FormatException();
				}
			}
			else
			{
				Skip();
				int num = i;
				for (; i < s.Length && (char.IsDigit(s[i]) || s[i] == '.'); i++)
				{
				}
				result = decimal.Parse(s.AsSpan(num, i - num), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
			}
			while (Eat('%'))
			{
				result /= 100m;
				percent = true;
			}
			return result;
		}
		decimal Product(out bool percent)
		{
			decimal result2 = Factor(out percent);
			while (true)
			{
				bool percent2;
				if (Eat('*'))
				{
					result2 *= Factor(out percent2);
				}
				else
				{
					if (!Eat('/'))
					{
						break;
					}
					result2 /= Factor(out percent2);
				}
				percent = false;
			}
			return result2;
		}
		void Skip()
		{
			for (; i < s.Length && char.IsWhiteSpace(s[i]); i++)
			{
			}
		}
		decimal Sum()
		{
			bool percent3;
			decimal num2 = Product(out percent3);
			while (true)
			{
				int num3 = (Eat('+') ? 1 : (Eat('-') ? (-1) : 0));
				if (num3 == 0)
				{
					break;
				}
				bool percent4;
				decimal num4 = Product(out percent4);
				num2 += (decimal)num3 * (percent4 ? (num2 * num4) : num4);
			}
			return num2;
		}
	}
}
