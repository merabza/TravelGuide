using SystemTools.SystemToolsShared;

namespace TravelGuide.Menu.Lists;

//მოტოციკლების რედაქტორის ჩანაწერი — ბაზის ჩანაწერის ასლი, რომელსაც ველების რედაქტორები ცვლიან. Id ბაზის
//ჩანაწერის იდენტიფიკატორია, რომლითაც შენახვისას ბმული ჩანაწერი მოიძებნება (გასაღები კი შეიძლება უკვე
//შეცვლილი იყოს); ახალ ჩანაწერს ის ჯერ არ აქვს (0). გასაღები null შეიძლება იყოს — ახალი ჩანაწერის ველის
//ნაგულისხმევი მნიშვნელობა null-ია და შეყვანისას ცარიელი Enter მას ასე ტოვებს
public sealed class MotorcycleItem : ItemData
{
    public int Id { get; init; }
    public string? MotorcycleKey { get; set; }
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public int ReleaseYear { get; set; }
    public string? StateNumber { get; set; }

    //გასაღები MotorcycleKey ველია — ის ბაზაში უნიკალურია
    public override string? GetItemKey()
    {
        return MotorcycleKey;
    }
}
