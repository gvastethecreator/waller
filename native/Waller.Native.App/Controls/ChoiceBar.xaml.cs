using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Waller.Native.App.Controls;

/// <summary>One choice out of a few, side by side. The mark travels to the new choice.</summary>
public sealed partial class ChoiceBar : UserControl
{
    private readonly MotionValue position;
    private int selected = -1;

    public ChoiceBar()
    {
        InitializeComponent();
        position = new MotionValue(0, _ => DrawIndicator(), seconds: 0.28, damping: 0.85, precision: 0.002);
    }

    /// <summary>People chose another option; carries its position.</summary>
    public event Action<int>? Chosen;

    public void Show(string name, IReadOnlyList<string> labels, int selected)
    {
        ArgumentNullException.ThrowIfNull(labels);
        AutomationProperties.SetName(this, name);
        while (Choices.Children.Count < labels.Count)
        {
            var index = Choices.Children.Count;
            var choice = new RadioButton
            {
                GroupName = $"{nameof(ChoiceBar)}{GetHashCode()}",
                Style = (Style)Resources["ChoiceStyle"],
            };
            choice.Checked += (_, _) => Choose(index);
            Choices.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(choice, index);
            Choices.Children.Add(choice);
        }

        for (var index = 0; index < labels.Count; index++)
        {
            var choice = (RadioButton)Choices.Children[index];
            choice.Content = labels[index];
            AutomationProperties.SetAutomationId(choice, $"{AutomationProperties.GetAutomationId(this)}{index}");
        }

        var isFirst = this.selected < 0;
        this.selected = selected;
        ((RadioButton)Choices.Children[selected]).IsChecked = true;
        if (isFirst)
        {
            position.Jump(selected);
        }
        else
        {
            position.To(selected);
        }
    }

    private void Choose(int index)
    {
        if (index == selected)
        {
            return;
        }

        selected = index;
        position.To(index);
        Chosen?.Invoke(index);
    }

    private void OnChoicesSizeChanged(object sender, SizeChangedEventArgs args) => DrawIndicator();

    private void DrawIndicator()
    {
        var width = Choices.ActualWidth / Math.Max(1, Choices.Children.Count);
        Indicator.Width = Math.Max(0, width);
        IndicatorShift.TranslateX = position.Value * width;
    }
}
