using System;
using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

public sealed class QuoteWidget : WidgetView
{
	private static readonly string[] Lines = new string[30]
	{
		"Маленький шаг сегодня лучше идеального плана на завтра.", "Сделай сначала самое неприятное — остальной день будет лёгким.", "Ты не обязан быть лучшим. Достаточно быть лучше, чем вчера.", "Начни с пяти минут. Чаще всего этого хватает, чтобы втянуться.", "Отдых — это тоже часть работы.", "Если задача пугает, разбей её на кусочки поменьше.", "Записанная мысль — уже половина сделанного дела.", "Хорошее настроение — тоже результат, его можно планировать.", "Делай так, чтобы через год было чем гордиться.", "Не жди вдохновения: оно приходит во время работы.",
		"Самая продуктивная привычка — заканчивать начатое.", "Сравнивай себя только с собой вчерашним.", "Скорость не важна, если ты идёшь в нужную сторону.", "Каждая ошибка — это бесплатный урок.", "Сегодня отличный день, чтобы попробовать что-то новое.", "Порядок на столе помогает навести порядок в голове.", "Сначала сделай, потом сделай хорошо, потом — красиво.", "Отложи телефон на час и посмотри, сколько успеешь.", "Лучшее время начать было вчера. Следующее лучшее — сейчас.", "Пей воду, делай перерывы, смотри вдаль — глаза скажут спасибо.",
		"Твоя идея ничего не стоит, пока ты её не попробовал.", "Спроси себя: что самое важное я могу сделать прямо сейчас?", "Большие дела складываются из скучных повторений.", "Не бойся показывать незаконченное — так быстрее становится лучше.", "Устал — отдохни, а не бросай.", "Пусть сегодня будет хотя бы одно дело, которым ты доволен.", "Ясная цель экономит больше времени, чем быстрая работа.", "Улыбнись — ты уже на шаг дальше, чем вчера.", "Простое решение, сделанное сегодня, лучше сложного, отложенного навсегда.", "Каждый мастер когда-то был новичком."
	};

	public QuoteWidget()
		: base(330.0, 140.0)
	{
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock textBlock = Big("“", 40.0);
		textBlock.Margin = new Thickness(0.0, -8.0, 0.0, -18.0);
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
		TextBlock textBlock2 = Txt(Lines[DateTime.Today.DayOfYear % Lines.Length], 15.5, "FgBrush", FontWeights.Medium);
		textBlock2.TextWrapping = TextWrapping.Wrap;
		textBlock2.TextTrimming = TextTrimming.None;
		textBlock2.LineHeight = 21.0;
		TextBlock textBlock3 = Txt("мысль дня", 11.0, "FgFaintBrush");
		textBlock3.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
		stackPanel.Children.Add(textBlock);
		stackPanel.Children.Add(textBlock2);
		stackPanel.Children.Add(textBlock3);
		Child = stackPanel;
	}
}
