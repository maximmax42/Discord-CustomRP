using System;
using Avalonia.Controls;
#if DEBUG
using Avalonia;
using Avalonia.Diagnostics;
#endif
using CustomRPC.Core;
using CustomRPC.Properties;

namespace CustomRPC.Avalonia;

public partial class MainWindow : Window
{
    // ---------------------------------------------------------------------------
    // Binding direction — parity with the net48 WinForms MainForm, NO INPC retrofit:
    //
    // Settings.Default (ApplicationSettingsBase) is NOT INotifyPropertyChanged, so the
    // WinForms settings bindings were one-way-at-load (settings -> controls) plus
    // control -> settings live writes (DataSourceUpdateMode.OnPropertyChanged on each
    // control). This code-behind mirrors exactly that: LoadFromSettings() copies the
    // setting values into the controls once at window init, and every change handler
    // below writes the new value straight back into Settings.Default. There are
    // deliberately NO Avalonia TwoWay bindings to settings — those would require
    // retrofitting INotifyPropertyChanged onto the generated Settings class.
    //
    // Persistence: Settings.Default.Save() on window close (parity with the net48 app's
    // Utils.SaveSettings()).
    // ---------------------------------------------------------------------------
    public MainWindow()
    {
        InitializeComponent();
#if DEBUG
        this.AttachDevTools();
#endif

        // 1) one-way-at-load: settings -> controls
        LoadFromSettings();

        // 2) control -> settings live writes, wired after the load copy so load
        //    assignments don't re-write identical values
        nameBox.TextChanged += (_, _) => Settings.Default.name = nameBox.Text;
        detailsBox.TextChanged += (_, _) => Settings.Default.details = detailsBox.Text;
        detailsUrlBox.TextChanged += (_, _) => Settings.Default.detailsURL = detailsUrlBox.Text;
        stateBox.TextChanged += (_, _) => Settings.Default.state = stateBox.Text;
        stateUrlBox.TextChanged += (_, _) => Settings.Default.stateURL = stateUrlBox.Text;
        largeKeyBox.TextChanged += (_, _) => Settings.Default.largeKey = largeKeyBox.Text;
        largeTextBox.TextChanged += (_, _) => Settings.Default.largeText = largeTextBox.Text;
        largeUrlBox.TextChanged += (_, _) => Settings.Default.largeURL = largeUrlBox.Text;
        smallKeyBox.TextChanged += (_, _) => Settings.Default.smallKey = smallKeyBox.Text;
        smallTextBox.TextChanged += (_, _) => Settings.Default.smallText = smallTextBox.Text;
        smallUrlBox.TextChanged += (_, _) => Settings.Default.smallURL = smallUrlBox.Text;
        button1TextBox.TextChanged += (_, _) => Settings.Default.button1Text = button1TextBox.Text;
        button1UrlBox.TextChanged += (_, _) => Settings.Default.button1URL = button1UrlBox.Text;
        button2TextBox.TextChanged += (_, _) => Settings.Default.button2Text = button2TextBox.Text;
        button2UrlBox.TextChanged += (_, _) => Settings.Default.button2URL = button2UrlBox.Text;

        // Party fields: written back as decimal (the Designer property type). The app's
        // party clamp (CustomRPC.Core ClampParty) is NOT applied here — later batch.
        partySizePicker.ValueChanged += (_, _) => Settings.Default.partySize = partySizePicker.Value ?? 0m;
        partyMaxPicker.ValueChanged += (_, _) => Settings.Default.partyMax = partyMaxPicker.Value ?? 0m;

        // Timestamps mode: ComboBox item order matches the TimestampType numeric order
        // (SinceLastConnection=0, SinceStartup=1, LocalTime=2, Custom=3, SincePresenceUpdate=4;
        // the enum is test-locked in CustomRPC.Core.Tests).
        timestampsComboBox.SelectionChanged += (_, _) =>
        {
            if (timestampsComboBox.SelectedIndex >= 0)
                Settings.Default.timestamps = (int)(TimestampType)timestampsComboBox.SelectedIndex;
            SyncCustomTimestampsEnabled();
        };

        // Custom timestamps: DatePicker (date part) + TimePicker (time part) are combined
        // into the single DateTime setting with Kind = Unspecified (see CombinedTimestamp).
        timestampStartDatePicker.SelectedDateChanged += (_, _) =>
            Settings.Default.customTimestamp = CombinedTimestamp(timestampStartDatePicker, timestampStartTimePicker);
        timestampStartTimePicker.SelectedTimeChanged += (_, _) =>
            Settings.Default.customTimestamp = CombinedTimestamp(timestampStartDatePicker, timestampStartTimePicker);

        timestampEndCheckBox.IsCheckedChanged += (_, _) =>
        {
            Settings.Default.customTimestampEndEnabled = timestampEndCheckBox.IsChecked == true;
            SyncTimestampEndEnabled();
        };
        timestampEndDatePicker.SelectedDateChanged += (_, _) =>
            Settings.Default.customTimestampEnd = CombinedTimestamp(timestampEndDatePicker, timestampEndTimePicker);
        timestampEndTimePicker.SelectedTimeChanged += (_, _) =>
            Settings.Default.customTimestampEnd = CombinedTimestamp(timestampEndDatePicker, timestampEndTimePicker);

        // UI enable/disable mirrors the net48 MainForm: the entire custom-timestamp block
        // (start pickers, end checkbox, end pickers) is enabled only in Custom mode; the
        // end checkbox then gates the end pickers.
        SyncCustomTimestampsEnabled();
        SyncTimestampEndEnabled();
    }

    private void LoadFromSettings()
    {
        nameBox.Text = Settings.Default.name;
        detailsBox.Text = Settings.Default.details;
        detailsUrlBox.Text = Settings.Default.detailsURL;
        stateBox.Text = Settings.Default.state;
        stateUrlBox.Text = Settings.Default.stateURL;
        partySizePicker.Value = Settings.Default.partySize;
        partyMaxPicker.Value = Settings.Default.partyMax;
        timestampsComboBox.SelectedIndex = Settings.Default.timestamps;
        SetTimestamp(timestampStartDatePicker, timestampStartTimePicker, Settings.Default.customTimestamp);
        timestampEndCheckBox.IsChecked = Settings.Default.customTimestampEndEnabled;
        SetTimestamp(timestampEndDatePicker, timestampEndTimePicker, Settings.Default.customTimestampEnd);
        largeKeyBox.Text = Settings.Default.largeKey;
        largeTextBox.Text = Settings.Default.largeText;
        largeUrlBox.Text = Settings.Default.largeURL;
        smallKeyBox.Text = Settings.Default.smallKey;
        smallTextBox.Text = Settings.Default.smallText;
        smallUrlBox.Text = Settings.Default.smallURL;
        button1TextBox.Text = Settings.Default.button1Text;
        button1UrlBox.Text = Settings.Default.button1URL;
        button2TextBox.Text = Settings.Default.button2Text;
        button2UrlBox.Text = Settings.Default.button2URL;
    }

    // The custom timestamp setting is one DateTime with Kind = Unspecified. The DatePicker
    // gives the date part, the TimePicker the time part; a cleared picker falls back to the
    // Designer default part (1969-01-01 / 00:00:00) so the setting never becomes null.
    private static DateTime CombinedTimestamp(DatePicker datePicker, TimePicker timePicker)
    {
        var date = datePicker.SelectedDate?.DateTime.Date ?? new DateTime(1969, 1, 1);
        var time = timePicker.SelectedTime ?? TimeSpan.Zero;
        return date + time; // Kind stays Unspecified (DateTimeOffset.DateTime)
    }

    private static void SetTimestamp(DatePicker datePicker, TimePicker timePicker, DateTime value)
    {
        datePicker.SelectedDate = new DateTimeOffset(value);
        timePicker.SelectedTime = value.TimeOfDay;
    }

    private void SyncCustomTimestampsEnabled()
    {
        bool isCustom = timestampsComboBox.SelectedIndex == (int)TimestampType.Custom;
        // Parity: net48 disables the WHOLE custom-timestamp block (start pickers, end
        // checkbox and end pickers) when the mode is not Custom — they are all children
        // of tableLayoutPanelCustomTimestamps, enabled only in Custom mode. Within Custom
        // mode the end checkbox gates only the end pickers (SyncTimestampEndEnabled).
        timestampStartDatePicker.IsEnabled = isCustom;
        timestampStartTimePicker.IsEnabled = isCustom;
        timestampEndCheckBox.IsEnabled = isCustom;
        if (isCustom)
            SyncTimestampEndEnabled();
        else
        {
            timestampEndDatePicker.IsEnabled = false;
            timestampEndTimePicker.IsEnabled = false;
        }
    }

    private void SyncTimestampEndEnabled()
    {
        bool endEnabled = timestampEndCheckBox.IsChecked == true;
        timestampEndDatePicker.IsEnabled = endEnabled;
        timestampEndTimePicker.IsEnabled = endEnabled;
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        try
        {
            Settings.Default.Save();
        }
        catch (Exception ex)
        {
            // Parity with Utils.SaveSettings() (net48 shows a MessageBox); the shell logs instead.
            Console.Error.WriteLine("Failed to save settings: " + ex.Message);
        }
    }
}
