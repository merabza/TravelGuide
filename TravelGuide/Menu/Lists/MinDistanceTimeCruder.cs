using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppCliTools.CliParameters;
using AppCliTools.CliParameters.Cruders;
using AppCliTools.LibDataInput;
using SystemTools.SystemToolsShared;
using TravelGuideCore.Domain.MinDistanceTimeModels;
using TravelGuideRepoInterfaces;

namespace TravelGuide.Menu.Lists;

//მინიმალური გზის დროების ცნობარის რედაქტორი. ჩანაწერები ინახება ბაზის MinDistanceTimes ცხრილში, რომელსაც
//ვებ-აპიც იყენებს. ჩანაწერის გასაღები თვითონ დროა hh:mm ფორმატით, ამიტომ ცალკე სახელი არ სჭირდება
public sealed class MinDistanceTimeCruder : Cruder
{
    private readonly ITravelGuideRepository _travelGuideRepository;

    public MinDistanceTimeCruder(ITravelGuideRepository travelGuideRepository) : base("Min Distance Time",
        "Min Distance Times", false, false)
    {
        _travelGuideRepository = travelGuideRepository;
    }

    internal static string GetKey(TimeSpan value)
    {
        return value.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
    }

    private List<TimeSpan> GetMinDistanceTimes()
    {
        try
        {
            return _travelGuideRepository.GetMinDistanceTimes();
        }
        catch (Exception e)
        {
            //ბაზასთან დაკავშირება ვერ მოხერხდა — მენიუ ცარიელი სიით აეწყობა
            StShared.WriteException(e, true);
            return [];
        }
    }

    protected override Dictionary<string, ItemData> GetCrudersDictionary()
    {
        return GetMinDistanceTimes().DistinctBy(GetKey)
            .ToDictionary(GetKey, ItemData (v) => new TextItemData { Text = GetKey(v) });
    }

    protected override ItemData CreateNewItem(string? recordKey, ItemData? defaultItemData)
    {
        return new TextItemData();
    }

    public override bool ContainsRecordWithKey(string recordKey)
    {
        return GetMinDistanceTimes().Any(x => GetKey(x) == recordKey);
    }

    protected override ValueTask RemoveRecordWithKey(string recordKey, CancellationToken cancellationToken = default)
    {
        if (!TimeSpan.TryParse(recordKey, CultureInfo.InvariantCulture, out TimeSpan value))
        {
            StShared.WriteErrorLine($"{recordKey} is not valid {CrudName}", true);
            return ValueTask.CompletedTask;
        }

        MinDistanceTimeModel minDistanceTime = _travelGuideRepository.GetMinDistanceTime(value) ??
                                               throw new InvalidOperationException(
                                                   $"{CrudName} {recordKey} not found");
        _travelGuideRepository.DeleteMinDistanceTime(minDistanceTime);

        _travelGuideRepository.SaveChanges();
        return ValueTask.CompletedTask;
    }

    protected override ValueTask AddRecordWithKey(string recordKey, ItemData newRecord,
        CancellationToken cancellationToken = default)
    {
        if (!TimeSpan.TryParse(recordKey, CultureInfo.InvariantCulture, out TimeSpan value))
        {
            StShared.WriteErrorLine($"{recordKey} is not valid {CrudName}", true);
            return ValueTask.CompletedTask;
        }

        _travelGuideRepository.CreateMinDistanceTime(new MinDistanceTimeModel { MinDistanceTime = value });

        _travelGuideRepository.SaveChanges();
        return ValueTask.CompletedTask;
    }

    protected override ValueTask<string?> InputNewRecordName(CancellationToken cancellationToken = default)
    {
        try
        {
            TimeSpan value = Inputer.InputTimeSpan($"New {CrudName}", TimeSpan.Zero);
            return ValueTask.FromResult<string?>(GetKey(value));
        }
        catch (DataInputEscapeException)
        {
            return ValueTask.FromResult<string?>(null);
        }
    }
}
