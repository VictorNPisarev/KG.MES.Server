namespace KG.MES.Main.Models;

/// <summary>
/// Запись из справочника KANTKAT_KANTEL (Klaes).
/// </summary>
public class KantKatItem
{
	public long KanId { get; set; }
	public DateTime? KanModDate { get; set; }
	public long? KanModUser { get; set; }
	public string? KanKurzbezeichnung { get; set; }
	public string? KanBezeichnung { get; set; }
	public long? KanProduktgruppe { get; set; }
	public long? KanLieferant { get; set; }
	public int? KanPreisbasis { get; set; }
	public double? KanVerschnitt { get; set; }
	public string? KanDrucktext { get; set; }
	public string? KanHolzart { get; set; }
	public long? KanKantelaufbau { get; set; }
	public long? KanKantelformAussen { get; set; }
	public long? KanKantelformInnen { get; set; }
	public double? KanStaerkeVon { get; set; }
	public double? KanStaerkeBis { get; set; }
	public double? KanBreiteVon { get; set; }
	public double? KanBreiteBis { get; set; }
	public double? KanLaengeVon { get; set; }
	public double? KanLaengeBis { get; set; }
	public string? KanProfiltypen { get; set; }
	public string? KanKantelholzart { get; set; }
	public double? KanKantelstaerke { get; set; }
	public double? KanKantelbreite { get; set; }
	public double? KanLaengenzugabe { get; set; }
	public double? KanReststuecklaenge { get; set; }
	public long? KanFolgekantel { get; set; }
	public double? KanFolgebreite { get; set; }
	public int? DatenblobLength { get; set; }
}
