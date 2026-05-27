// ============================================================
//  EditAllocationPage.xaml
// ============================================================
//  <ContentPage Title="Edit Allocation">
//      <ScrollView>
//          <VerticalStackLayout Padding="16" Spacing="12">
//
//              <!-- header -->
//              <Label Text="{Binding HeaderText}" FontSize="18" />
//              <Label Text="{Binding RemainingHoursLabel}"
//                     TextColor="{Binding IsOverAllocated, Converter={StaticResource BoolToRedConverter}}" />
//
//              <!-- fields -->
//              <Label Text="Hours" />
//              <Entry  Text="{Binding Allocation.Hours, Mode=TwoWay}" Keyboard="Numeric" />
//
//              <Label Text="Cost Code" />
//              <Picker ItemsSource="{Binding CostCodes}"
//                      SelectedItem="{Binding Allocation.CostCode, Mode=TwoWay}"
//                      ItemDisplayBinding="{Binding Description}" />
//
//              <Label Text="Memo" />
//              <Editor Text="{Binding Allocation.Memo, Mode=TwoWay}" HeightRequest="80" />
//
//              <HorizontalStackLayout Spacing="8">
//                  <CheckBox IsChecked="{Binding Allocation.IsBillable, Mode=TwoWay}" />
//                  <Label Text="Billable" VerticalOptions="Center" />
//              </HorizontalStackLayout>
//
//              <!-- validation banner -->
//              <Label Text="{Binding ValidationError}"
//                     IsVisible="{Binding HasValidationError}"
//                     TextColor="Red" />
//
//              <!-- actions -->
//              <Grid ColumnDefinitions="*,*,*" ColumnSpacing="8">
//                  <Button Grid.Column="0" Text="Save"      Command="{Binding SaveCommand}"      />
//                  <Button Grid.Column="1" Text="Duplicate" Command="{Binding DuplicateCommand}" />
//                  <Button Grid.Column="2" Text="Delete"    Command="{Binding DeleteCommand}"    />
//              </Grid>
//
//              <Button Text="Cancel" Command="{Binding CancelCommand}" />
//
//              <ActivityIndicator IsRunning="{Binding IsBusy}" IsVisible="{Binding IsBusy}" />
//          </VerticalStackLayout>
//      </ScrollView>
//  </ContentPage>
// ============================================================

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;

namespace FieldManagement.Demo;

public class EmployeeAllocation : INotifyPropertyChanged
{
    [Key] public long Id { get; set; }
    public long EmployeeId { get; set; }
    public long TimecardId { get; set; }

    private decimal _hours;
    public decimal Hours
    {
        get => _hours;
        set { _hours = value; Raise(nameof(Hours)); }
    }

    private string _memo;
    public string Memo
    {
        get => _memo;
        set { _memo = value; Raise(nameof(Memo)); }
    }

    private bool _isBillable;
    public bool IsBillable
    {
        get => _isBillable;
        set { _isBillable = value; Raise(nameof(IsBillable)); }
    }

    public CostCode CostCode { get; set; }

    public event PropertyChangedEventHandler PropertyChanged;
    private void Raise(string n) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

public class EditAllocationViewModel : INotifyPropertyChanged
{
    private readonly AppDbContext _db;
    private readonly INavigation  _nav;
    private readonly IDialog      _dialog;
    private readonly IAuditLog    _audit;

    public EmployeeAllocation Allocation { get; private set; }
    public ObservableCollection<CostCode> CostCodes { get; } = new();

    public string HeaderText          { get; private set; }
    public string RemainingHoursLabel => $"Remaining today: {RemainingHours:0.00} hrs";
    public decimal RemainingHours     { get; private set; }
    public bool   IsOverAllocated     => Allocation?.Hours > RemainingHours;
    public string ValidationError     { get; private set; }
    public bool   HasValidationError  => !string.IsNullOrEmpty(ValidationError);
    public bool   IsBusy              { get; private set; }

    public ICommand SaveCommand      { get; }
    public ICommand CancelCommand    { get; }
    public ICommand DuplicateCommand { get; }
    public ICommand DeleteCommand    { get; }

    public EditAllocationViewModel(AppDbContext db, INavigation nav, IDialog dialog, IAuditLog audit)
    {
        _db = db; _nav = nav; _dialog = dialog; _audit = audit;
        SaveCommand      = new Command(async () => await SaveAsync());
        CancelCommand    = new Command(async () => await CancelAsync());
        DuplicateCommand = new Command(async () => await DuplicateAsync());
        DeleteCommand    = new Command(async () => await DeleteAsync());
    }

    public async Task LoadAsync(long allocationId)
    {
        IsBusy = true;
        Allocation = await _db.Allocations
            .Include(a => a.CostCode)
            .FirstAsync(a => a.Id == allocationId);

        foreach (var c in await _db.CostCodes.ToListAsync())
            CostCodes.Add(c);

        var dayTotal = await _db.Allocations
            .Where(a => a.TimecardId == Allocation.TimecardId && a.Id != Allocation.Id)
            .SumAsync(a => a.Hours);
        RemainingHours = 24m - dayTotal;

        HeaderText = $"Allocation #{Allocation.Id}";
        IsBusy = false;
    }

    private bool Validate()
    {
        if (Allocation.Hours <= 0)
            { ValidationError = "Hours must be greater than zero."; return false; }
        if (Allocation.CostCode == null)
            { ValidationError = "Cost code is required.";          return false; }
        ValidationError = null;
        return true;
    }

    private async Task SaveAsync()
    {
        if (!Validate()) return;
        if (!await _dialog.ConfirmAsync("Save changes?")) return;

        IsBusy = true;
        await _db.SaveChangesAsync();
        _audit.Write($"Allocation {Allocation.Id} updated");
        IsBusy = false;

        await _nav.PopAsync();
    }

    private async Task CancelAsync() => await _nav.PopAsync();

    private async Task DuplicateAsync()
    {
        var copy = new EmployeeAllocation
        {
            EmployeeId = Allocation.EmployeeId,
            TimecardId = Allocation.TimecardId,
            Hours      = Allocation.Hours,
            Memo       = Allocation.Memo,
            IsBillable = Allocation.IsBillable,
            CostCode   = Allocation.CostCode,
        };
        _db.Allocations.Add(copy);
        await _db.SaveChangesAsync();
        await _dialog.AlertAsync("Duplicated");
    }

    private async Task DeleteAsync()
    {
        if (!await _dialog.ConfirmAsync("Delete this allocation?")) return;
        _db.Allocations.Remove(Allocation);
        await _db.SaveChangesAsync();
        await _nav.PopAsync();
    }

    public event PropertyChangedEventHandler PropertyChanged;
}

// stubs
public class CostCode { [Key] public long Id { get; set; } public string Description { get; set; } }
public interface INavigation { Task PopAsync(); }
public interface IDialog     { Task<bool> ConfirmAsync(string m); Task AlertAsync(string m); }
public interface IAuditLog   { void Write(string m); }
public class AppDbContext : DbContext
{
    public DbSet<EmployeeAllocation> Allocations { get; set; }
    public DbSet<CostCode>           CostCodes   { get; set; }
}
public class Command : ICommand
{
    private readonly Func<Task> _exec;
    public Command(Func<Task> exec) => _exec = exec;
    public bool CanExecute(object _) => true;
    public void Execute(object _)    => _ = _exec();
    public event EventHandler CanExecuteChanged;
}
