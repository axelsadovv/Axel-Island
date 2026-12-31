using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace VisualWinda;

public static class Characters
{
	public static readonly CharacterDef[] All = new CharacterDef[20]
	{
		Def("cat", "Котик", 'B', "B=#F4A259 D=#3B2416 P=#FF8FA3 E=#1B1B1F M=#3B2416 W=#FFF3E0", ".D........D.", "DBD......DBD", "DBBD....DBBD", "DBBBDDDDBBBD", "DBBBBBBBBBBD", "DBBEBBBBEBBD", "DBBEBBBBEBBD", "DPBBBWWBBBPD", "DBBBBMMBBBBD", ".DBBBBBBBBD.", "..DDDDDDDD.."),
		Def("fox", "Лиса", 'B', "B=#FF7A2F W=#FFF4E8 D=#3A1F10 E=#1B1B1F M=#3A1F10", "D..........D", "DD........DD", "DBD......DBD", "DBBDDDDDDBBD", "DBBBBBBBBBBD", "DBBEBBBBEBBD", "DBBEBBBBEBBD", "DWWBBBBBBWWD", ".DWWWWWWWWD.", "..DWWMMWWD..", "...DDDDDD..."),
		Def("frog", "Лягушка", 'W', "B=#5BC236 D=#1E3D12 W=#FFFFFF E=#111111 P=#FF8FA3 M=#1E3D12", ".DDD....DDD.", "DWWWD..DWWWD", "DWEWDDDDWEWD", "DWEWBBBBWEWD", "DBBBBBBBBBBD", "DBBBBBBBBBBD", "DPBBBBBBBBPD", "DBMBBBBBBMBD", "DBBMMMMMMBBD", ".DBBBBBBBBD.", "..DDDDDDDD.."),
		Def("panda", "Панда", 'K', "W=#FFFFFF K=#2B2B2E D=#2B2B2E E=#FFFFFF M=#2B2B2E", ".KK......KK.", "KKKDDDDDDKKK", "KKWWWWWWWWKK", ".DWWWWWWWWD.", "DWKKWWWWKKWD", "DWKEWWWWEKWD", "DWKKWWWWKKWD", "DWWWWKKWWWWD", "DWWWWMMWWWWD", ".DWWWWWWWWD.", "..DDDDDDDD.."),
		Def("penguin", "Пингвин", 'W', "K=#23262E W=#FFFFFF O=#FF9F0A E=#111111 D=#111318", "...DDDDDD...", "..DKKKKKKD..", ".DKKKKKKKKD.", "DKKWWKKWWKKD", "DKWWWWWWWWKD", "DKWEWWWWEWKD", "DKWEWOOWEWKD", "DKWWWOOWWWKD", "DKWWWWWWWWKD", ".DKWWWWWWKD.", "..DDDDDDDD.."),
		Def("robot", "Робот", 'K', "S=#A9B4C2 D=#3A4250 K=#14202E E=#4CE0FF M=#4CE0FF Y=#FFD60A", ".....YY.....", ".....DD.....", ".DDDDDDDDDD.", "DSSSSSSSSSSD", "DSKKKKKKKKSD", "DSKEKKKKEKSD", "DSKEKKKKEKSD", "DSKKKMMKKKSD", "DSSSSSSSSSSD", ".DDDDDDDDDD.", "..D......D.."),
		Def("ghost", "Призрак", 'W', "W=#F2F0FF D=#6C63A8 E=#2A2550 P=#FFB3C7 M=#2A2550", "...DDDDDD...", "..DWWWWWWD..", ".DWWWWWWWWD.", "DWWWWWWWWWWD", "DWWEWWWWEWWD", "DWWEWWWWEWWD", "DWPWWWWWWPWD", "DWWWWMMWWWWD", "DWWWWWWWWWWD", "DWDWWDDWWDWD", ".D.DD..DD.D."),
		Def("mushroom", "Грибок", 'C', "R=#E5484D W=#FFFFFF D=#4A2A1C C=#F6E7CB E=#2B1A12 P=#FF9FB0 M=#2B1A12", "...DDDDDD...", ".DDRRWRRRDD.", "DRRRRRRWWRRD", "DRWWRRRRRRRD", "DDDDDDDDDDDD", ".DCCCCCCCCD.", ".DCECCCCECD.", ".DCECCCCECD.", ".DPCCMMCCPD.", ".DCCCCCCCCD.", "..DDDDDDDD.."),
		Def("slime", "Слайм", 'B', "B=#4FA3FF L=#A8D4FF D=#1D4E8C E=#0E2340 P=#FF9FC0 M=#0E2340", "............", ".....DD.....", "....DBBD....", "...DBLBBD...", "..DBLBBBBD..", ".DBBEBBEBBD.", ".DBBEBBEBBD.", "DBPBBBBBBPBD", "DBBBBMMBBBBD", "DBBBBBBBBBBD", ".DDDDDDDDDD."),
		Def("owl", "Сова", 'W', "B=#8B5E3C L=#D8B48A W=#FFFFFF O=#FFB020 D=#3B2716 E=#1B1B1F", ".D........D.", ".DD......DD.", ".DBDDDDDDBD.", "DBBBBBBBBBBD", "DBWWWBBWWWBD", "DBWEWBBWEWBD", "DBWWWBBWWWBD", "DBBBBOOBBBBD", "DBLLLBBLLLBD", "DBBLLLLLLBBD", ".DDDDDDDDDD."),
		Def("bunny", "Зайчик", 'W', "W=#FFFFFF P=#FFB3C7 D=#5A4A55 E=#2A2228 M=#5A4A55", "..DD....DD..", ".DWPD..DPWD.", ".DWPD..DPWD.", ".DWWDDDDWWD.", "DWWWWWWWWWWD", "DWWEWWWWEWWD", "DWWEWWWWEWWD", "DPWWWPPWWWPD", "DWWWWMMWWWWD", ".DWWWWWWWWD.", "..DDDDDDDD.."),
		Def("bear", "Мишка", 'B', "B=#A0673D L=#E0B58A D=#3B2416 K=#2A1A10 E=#1B1B1F M=#3B2416", ".DD......DD.", "DBBD....DBBD", "DBLDDDDDDLBD", "DBBBBBBBBBBD", "DBBBBBBBBBBD", "DBBEBBBBEBBD", "DBBEBBBBEBBD", "DBBBLLLLBBBD", "DBBBLKKLBBBD", ".DBBLMMLBBD.", "..DDDDDDDD.."),
		Def("dragon", "Дракончик", 'V', "V=#8E6CFF L=#C9B8FF Y=#FFD60A D=#2E1F66 K=#2E1F66 E=#140C30 M=#2E1F66", ".Y........Y.", ".YD......DY.", "..DDDDDDDD..", ".DVVVVVVVVD.", "DVVVVVVVVVVD", "DVVEVVVVEVVD", "DVVEVVVVEVVD", "DVVVVVVVVVVD", "DVLLLLLLLLVD", ".DLKLMMLKLD.", "..DDDDDDDD.."),
		Def("duck", "Утёнок", 'Y', "Y=#FFD43B O=#FF8A00 D=#6B4A00 E=#1B1B1F P=#FF9FB0", "....DDDD....", "...DYYYYD...", "..DYYYYYYD..", ".DYYYYYYYYD.", "DYYEYYYYEYYD", "DYYEYYYYEYYD", "DYPYOOOOYPYD", "DYYOOOOOOYYD", "DYYYOOOOYYYD", ".DYYYYYYYYD.", "..DDDDDDDD.."),
		Def("alien", "Пришелец", 'K', "G=#7CE07A K=#101418 E=#FFFFFF Y=#FFD60A D=#1E4D1D M=#1E4D1D", ".Y........Y.", "..D......D..", "..DDDDDDDD..", ".DGGGGGGGGD.", "DGGGGGGGGGGD", "DGKKKGGKKKGD", "DGKEKGGKEKGD", "DGKKKGGKKKGD", "DGGGGMMGGGGD", ".DGGGGGGGGD.", "..DDDDDDDD.."),
		Def("snowman", "Снеговик", 'W', "W=#F5F7FF D=#9AA7BF K=#1E1E24 O=#FF8A00 E=#1B1B1F M=#1B1B1F R=#E5303B", "...KKKKKK...", "...KKKKKK...", ".DKKKKKKKKD.", "DWWWWWWWWWWD", "DWWWWWWWWWWD", "DWWEWWWWEWWD", "DWWEWWWWEWWD", "DWWWWOOOWWWD", "DWWWWMMWWWWD", "DRRRRRRRRRRD", "..DRRDDDDD.."),
		Def("frost", "Дед Мороз", 'S', "R=#E5303B W=#FFFFFF S=#FFD3B0 D=#7A3A2A E=#1B1B1F P=#FF8FA3 M=#7A3A2A", "....DDDDD...", "...DRRRRRDW.", "..DRRRRRRRDW", ".DWWWWWWWWWD", "DSSSSSSSSSSD", "DSSESSSSESSD", "DSSESSSSESSD", "DPSSSSSSSSPD", "DWWWWMMWWWWD", ".DWWWWWWWWD.", "..DDWWWWDD.."),
		Def("bullfinch", "Снегирь", 'G', "G=#8C8F99 R=#E8453C K=#18181C D=#2A2A30 E=#111111", "...DDDDDD...", "..DKKKKKKD..", ".DKKKKKKKKD.", "DKKGGGGGGKKD", "DGGGGGGGGGGD", "DGGEGGGGEGGD", "DGGEGKKGEGGD", "DRRRRRRRRRRD", "DRRRRRRRRRRD", ".DRRRRRRRRD.", "..DDDDDDDD.."),
		Def("ginger", "Пряник", 'B', "B=#C27A3E D=#6B3A1A W=#FFFFFF E=#2B1A12 P=#FF5A7A M=#2B1A12", "...DDDDDD...", "..DBBBBBBD..", ".DBBBBBBBBD.", "DBWBBBBBBWBD", "DBBBBBBBBBBD", "DBBEBBBBEBBD", "DBBEBBBBEBBD", "DPBBBBBBBBPD", "DBBBMMMMBBBD", ".DWBWBWBWBD.", "..DDDDDDDD.."),
		Def("deer", "Олень", 'B', "Y=#C8A06A B=#9A5B2E D=#4A2A14 E=#1B1B1F L=#E9C9A0 R=#FF2D2D", "Y.Y......Y.Y", ".YY......YY.", "..YDDDDDDY..", ".DBBBBBBBBD.", "DBBBBBBBBBBD", "DBBEBBBBEBBD", "DBBEBBBBEBBD", "DBBBLLLLBBBD", "DBBLLRRLLBBD", ".DBLLLLLLBD.", "..DDDDDDDD..")
	};

	public static readonly (Emotion e, string name)[] Emotions = new(Emotion, string)[7]
	{
		(Emotion.Love, "Любовь"),
		(Emotion.Angry, "Злость"),
		(Emotion.Surprise, "Удивление"),
		(Emotion.Cool, "Крутые очки"),
		(Emotion.Happy, "Радость"),
		(Emotion.Sad, "Грусть"),
		(Emotion.Sleep, "Сон")
	};

	private static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	private static CharacterDef Def(string id, string name, char under, string pal, params string[] rows)
	{
		Dictionary<char, Color> dictionary = new Dictionary<char, Color>();
		string[] array = pal.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			dictionary[text[0]] = C(text.Substring(2));
		}
		return new CharacterDef
		{
			Id = id,
			Name = name,
			Rows = rows,
			Palette = dictionary,
			Under = under
		};
	}

	public static CharacterDef Find(string id)
	{
		return All.FirstOrDefault((CharacterDef c) => c.Id == id);
	}
}
