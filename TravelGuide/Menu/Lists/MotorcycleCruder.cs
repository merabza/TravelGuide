using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppCliTools.CliParameters.Cruders;
using AppCliTools.CliParameters.FieldEditors;
using SystemTools.SystemToolsShared;
using TravelGuideCore.Domain.MotorcycleModels;
using TravelGuideRepoInterfaces;

namespace TravelGuide.Menu.Lists;

//მოტოციკლების სიის რედაქტორი. ჩანაწერები ინახება ბაზის Motorcycles ცხრილში, ჩანაწერის სახელი MotorcycleKey ველია.
//ვიზიტები მოტოციკლს იდენტიფიკატორით ეყრდნობა (Visits.MotorcycleId), ამიტომ, როგორც ცნობარების რედაქტორებში
//(LookupCruder), სახელი ჩანაწერის ველია (fieldKeyFromItem=true) და მისი შეცვლა ჩანაწერის ადგილზე განახლებაა
//(UpdateRecordWithKey) — MotorcycleId არ იცვლება. ჩარჩოს Record Name პუნქტი, რომელიც სახელს ჩანაწერის წაშლით და
//ახლის დამატებით ცვლიდა, აღარ ჩანს: VisitsNoCascadeDelete მიგრაციამდე ბაზა ამ წაშლისას მოტოციკლის ყველა ვიზიტს და
//მათი სურათების ჩანაწერებს კასკადით შლიდა, მის შემდეგ კი ვიზიტების მქონე მოტოციკლის წაშლაზე უარს ამბობს. ჩარჩოს
//ველის რედაქტორი გასაღების ცვლილებას ხედავს (Cruder.CheckRecordKeyChanged): სიის მენიუს თავიდან აწყობინებს და
//წარმატებისას ერთი დონით ზევით ბრუნდება. ვიზიტების მქონე მოტოციკლს რედაქტორი არ შლის (RemoveRecordWithKey)
public sealed class MotorcycleCruder : Cruder
{
    private readonly ITravelGuideRepository _travelGuideRepository;

    public MotorcycleCruder(ITravelGuideRepository travelGuideRepository) : base("Motorcycle", "Motorcycles", true)
    {
        _travelGuideRepository = travelGuideRepository;
        FieldEditors.Add(new TextFieldEditor(nameof(MotorcycleItem.MotorcycleKey)));
        FieldEditors.Add(new OptionalTextFieldEditor(nameof(MotorcycleItem.Manufacturer), true));
        FieldEditors.Add(new OptionalTextFieldEditor(nameof(MotorcycleItem.Model), true));
        FieldEditors.Add(new IntFieldEditor(nameof(MotorcycleItem.ReleaseYear), 0, true));
        FieldEditors.Add(new OptionalTextFieldEditor(nameof(MotorcycleItem.StateNumber), true));
    }

    private List<MotorcycleModel> GetMotorcycles()
    {
        try
        {
            return _travelGuideRepository.GetMotorcyclesList();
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
        //ველების რედაქტორები ჩანაწერის ასლს ცვლიან — ბმული ჩანაწერი შენახვისას იდენტიფიკატორით მოიძებნება
        List<MotorcycleModel> motorcyclesList = GetMotorcycles();
        return motorcyclesList.ToDictionary(k => k.MotorcycleKey, ItemData (v) => new MotorcycleItem
        {
            Id = v.MotorcycleId,
            MotorcycleKey = v.MotorcycleKey,
            Manufacturer = v.Manufacturer,
            Model = v.Model,
            ReleaseYear = v.ReleaseYear,
            StateNumber = v.StateNumber
        });
    }

    public override bool ContainsRecordWithKey(string recordKey)
    {
        Dictionary<string, ItemData> dict = GetCrudersDictionary();
        return dict.ContainsKey(recordKey);
    }

    protected override ItemData CreateNewItem(string? recordKey, ItemData? defaultItemData)
    {
        return new MotorcycleItem();
    }

    public override bool CheckValidation(ItemData item)
    {
        return item is MotorcycleItem motorcycleItem && IsValidKey(motorcycleItem.MotorcycleKey, motorcycleItem.Id);
    }

    protected override ValueTask AddRecordWithKey(string recordKey, ItemData newRecord,
        CancellationToken cancellationToken = default)
    {
        //recordKey აქ შემთხვევითი Guid-ია (fieldKeyFromItem) — გასაღები ჩანაწერის MotorcycleKey ველია. ახალ
        //მოტოციკლს იდენტიფიკატორი ჯერ არ აქვს, ამიტომ მისი გასაღები არცერთ არსებულ მოტოციკლს არ უნდა ეკავოს
        if (newRecord is not MotorcycleItem newMotorcycle || !IsValidKey(newMotorcycle.MotorcycleKey, 0))
        {
            return ValueTask.CompletedTask;
        }

        _travelGuideRepository.CreateMotorcycle(new MotorcycleModel
        {
            MotorcycleKey = newMotorcycle.MotorcycleKey,
            Manufacturer = newMotorcycle.Manufacturer,
            Model = newMotorcycle.Model,
            ReleaseYear = newMotorcycle.ReleaseYear,
            StateNumber = newMotorcycle.StateNumber
        });

        _travelGuideRepository.SaveChanges();
        return ValueTask.CompletedTask;
    }

    public override ValueTask UpdateRecordWithKey(string recordKey, ItemData newRecord,
        CancellationToken cancellationToken = default)
    {
        //ველის რედაქტორი ამას ყოველი ველის შემდეგ იძახებს. გასაღებიც შეიძლება შეცვლილი იყოს, ამიტომ ბმული ჩანაწერი
        //ძველი გასაღებით კი არა, ასლის იდენტიფიკატორით მოიძებნება და გასაღებიც ადგილზე იცვლება — MotorcycleId რჩება
        //და ვიზიტები მოტოციკლს არ კარგავენ
        if (newRecord is not MotorcycleItem newMotorcycle ||
            !IsValidKey(newMotorcycle.MotorcycleKey, newMotorcycle.Id))
        {
            return ValueTask.CompletedTask;
        }

        MotorcycleModel motorcycle = _travelGuideRepository.GetMotorcycleById(newMotorcycle.Id) ??
                                     throw new InvalidOperationException(
                                         $"Motorcycle with id {newMotorcycle.Id} not found");
        motorcycle.MotorcycleKey = newMotorcycle.MotorcycleKey;
        motorcycle.Manufacturer = newMotorcycle.Manufacturer;
        motorcycle.Model = newMotorcycle.Model;
        motorcycle.ReleaseYear = newMotorcycle.ReleaseYear;
        motorcycle.StateNumber = newMotorcycle.StateNumber;
        _travelGuideRepository.UpdateMotorcycle(motorcycle);

        _travelGuideRepository.SaveChanges();
        return ValueTask.CompletedTask;
    }

    protected override ValueTask RemoveRecordWithKey(string recordKey, CancellationToken cancellationToken = default)
    {
        MotorcycleModel motorcycle = _travelGuideRepository.GetMotorcycleByKey(recordKey) ??
                                     throw new InvalidOperationException($"Motorcycle with key {recordKey} not found");

        //ვიზიტების მქონე მოტოციკლის წაშლა უარიყოფა: VisitsNoCascadeDelete მიგრაციამდე ბაზა მის ვიზიტებს და მათი
        //სურათების ჩანაწერებს კასკადით წაშლიდა, მის შემდეგ კი შენახვა ჩავარდებოდა და წაშლა საზიარო კონტექსტში დარჩებოდა
        int visitsCount = _travelGuideRepository.GetVisitsCountByMotorcycleId(motorcycle.MotorcycleId);
        if (visitsCount > 0)
        {
            StShared.WriteErrorLine($"{CrudName} {recordKey} is used by {visitsCount} visits and cannot be deleted",
                true);
            return ValueTask.CompletedTask;
        }

        _travelGuideRepository.DeleteMotorcycle(motorcycle);

        _travelGuideRepository.SaveChanges();
        return ValueTask.CompletedTask;
    }

    //გასაღები სავალდებულოა და სხვა მოტოციკლს არ უნდა ეკავოს. უნიკალურობა ბაზის შედარებით მოწმდება, რომ უნიკალურ
    //ინდექსს დაემთხვეს — ინდექსზე ჩავარდნილი შენახვა ცვლილებას საზიარო კონტექსტში დატოვებდა
    private bool IsValidKey([NotNullWhen(true)] string? key, int motorcycleId)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            StShared.WriteErrorLine($"{CrudName} key is required", true);
            return false;
        }

        MotorcycleModel? keyOwner = _travelGuideRepository.GetMotorcycleByKey(key);
        if (keyOwner is null || keyOwner.MotorcycleId == motorcycleId)
        {
            return true;
        }

        StShared.WriteErrorLine($"{CrudName} with key {key} already exists", true);
        return false;
    }
}
