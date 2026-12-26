using System.Globalization;
using System.Xml.Linq;
using KG.MES.Main.Models;

namespace KG.MES.Main.Services;

public class KantKatXmlParser
{
	public List<KantKatItem> Parse(Stream stream, string fileName)
	{
		XDocument doc;
		try
		{
			doc = XDocument.Load(stream);
		}
		catch (Exception ex)
		{
			throw new InvalidOperationException($"Не удалось прочитать XML «{fileName}»: {ex.Message}");
		}

		var root = doc.Root;
		if (root == null)
			throw new InvalidOperationException($"Файл «{fileName}» пуст");

		// Ожидаем <NewDataSet> с <KANTKAT_KANTEL> внутри
		var records = root.Elements("KANTKAT_KANTEL").ToList();
		if (records.Count == 0)
			throw new InvalidOperationException(
				$"В файле «{fileName}» не найдены записи KANTKAT_KANTEL (root: {root.Name.LocalName})");

		return records.Select(ParseRecord).ToList();
	}

	private static KantKatItem ParseRecord(XElement el)
	{
		return new KantKatItem
		{
			KanId = GetLong(el, "KAN_ID") ?? 0,
			KanModDate = GetDate(el, "KAN_MODDATE"),
			KanModUser = GetLong(el, "KAN_MODUSER"),
			KanKurzbezeichnung = GetString(el, "KAN_KURZBEZEICHNUNG"),
			KanBezeichnung = GetString(el, "KAN_BEZEICHNUNG"),
			KanProduktgruppe = GetLong(el, "KAN_PRODUKTGRUPPE"),
			KanLieferant = GetLong(el, "KAN_LIEFERANT"),
			KanPreisbasis = GetInt(el, "KAN_PREISBASIS"),
			KanVerschnitt = GetDouble(el, "KAN_VERSCHNITT"),
			KanDrucktext = GetString(el, "KAN_DRUCKTEXT"),
			KanHolzart = GetString(el, "KAN_HOLZART"),
			KanKantelaufbau = GetLong(el, "KAN_KANTELAUFBAU"),
			KanKantelformAussen = GetLong(el, "KAN_KANTELFORM_AUSSEN"),
			KanKantelformInnen = GetLong(el, "KAN_KANTELFORM_INNEN"),
			KanStaerkeVon = GetDouble(el, "KAN_STAERKE_VON"),
			KanStaerkeBis = GetDouble(el, "KAN_STAERKE_BIS"),
			KanBreiteVon = GetDouble(el, "KAN_BREITE_VON"),
			KanBreiteBis = GetDouble(el, "KAN_BREITE_BIS"),
			KanLaengeVon = GetDouble(el, "KAN_LAENGE_VON"),
			KanLaengeBis = GetDouble(el, "KAN_LAENGE_BIS"),
			KanProfiltypen = GetString(el, "KAN_PROFILTYPEN"),
			KanKantelholzart = GetString(el, "KAN_KANTELHOLZART"),
			KanKantelstaerke = GetDouble(el, "KAN_KANTELSTAERKE"),
			KanKantelbreite = GetDouble(el, "KAN_KANTELBREITE"),
			KanLaengenzugabe = GetDouble(el, "KAN_LAENGENZUGABE"),
			KanReststuecklaenge = GetDouble(el, "KAN_RESTSTUECKLAENGE"),
			KanFolgekantel = GetLong(el, "KAN_FOLGEKANTEL"),
			KanFolgebreite = GetDouble(el, "KAN_FOLGEBREITE"),
			DatenblobLength = GetString(el, "KAN_DATENBLOB")?.Length
		};
	}

	private static string? GetString(XElement el, string name)
	{
		var value = el.Element(name)?.Value;
		return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
	}

	private static long? GetLong(XElement el, string name)
	{
		var s = GetString(el, name);
		return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
	}

	private static int? GetInt(XElement el, string name)
	{
		var s = GetString(el, name);
		return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
	}

	private static double? GetDouble(XElement el, string name)
	{
		var s = GetString(el, name);
		if (s == null) return null;
		var normalized = s.Replace(',', '.');
		return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
	}

	private static DateTime? GetDate(XElement el, string name)
	{
		var s = GetString(el, name);
		if (s == null) return null;
		return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var v)
			? v
			: null;
	}
}
