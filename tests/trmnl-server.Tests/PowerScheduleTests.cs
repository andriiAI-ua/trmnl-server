using System.Text.Json;

namespace Trmnl.Server.Tests;

public sealed class PowerScheduleTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 17, 50, 0);

    private static (string Label, string Value) Event(PowerStatus power)
    {
        var texts = DashboardRenderer.PowerTexts(power, Now);
        return (texts.EventLabel, texts.EventValue);
    }

    [Fact]
    public void EmergencyOutagesAreShown()
    {
        var power = new PowerStatus(false, false, 0, null, null, true, HasSchedule: false, Emergency: true);

        Assert.Equal(("Графік", "аварійні відключення"), Event(power));
    }

    [Fact]
    public void EmptyScheduleIsNotNoOutages()
    {
        var power = new PowerStatus(true, true, 230, null, null, true, HasSchedule: false);

        Assert.Equal(("Графік", "немає"), Event(power));
    }

    [Fact]
    public void ScheduleWithoutOutagesHasNoOutages()
    {
        var power = new PowerStatus(true, true, 230, null, null, true, HasSchedule: true);

        Assert.Equal(("Графік", "без вимкнень"), Event(power));
    }

    [Fact]
    public void WithoutTheCalendarTheOldTextStays()
    {
        Assert.Equal(("Графік", "без вимкнень"), Event(new PowerStatus(true, true, 230, null, null, true)));
        Assert.Equal(("Графік", "н/д"), Event(new PowerStatus(null, null, null, null, null, false)));
    }

    [Fact]
    public void KnownTimesComeBeforeTheEmergencyText()
    {
        var on = new DateTimeOffset(Now.AddHours(1));
        var power = new PowerStatus(false, false, 0, null, on, true, HasSchedule: true, Emergency: true);

        Assert.Equal("Увімкнення сьогодні", Event(power).Label);
    }

    [Theory]
    [InlineData("sensor.svitlo_city_1_1_next_power_off", "", "calendar.svitlo_city_1_1", "binary_sensor.svitlo_city_1_1_emergency_outages")]
    [InlineData("sensor.svitlo_city_1_1_next_power_off", "calendar.other", "calendar.other", "binary_sensor.svitlo_city_1_1_emergency_outages")]
    [InlineData("sensor.next_outage", "", "", "")]
    [InlineData("", "", "", "")]
    public void SvitloEntitiesComeFromTheNextPowerOffName(string nextOff, string schedule, string calendar, string emergency)
    {
        var options = new DashboardOptions { NextPowerOff = nextOff, PowerSchedule = schedule };

        Assert.Equal(calendar, options.PowerScheduleEntity);
        Assert.Equal(emergency, options.PowerEmergencyEntity);
    }

    [Fact]
    public void QueueComesFromHomeAssistant()
    {
        var calendar = State("off", """{"region":"city","queue":"3.2","now_status":"unknown","today_48half":[]}""");

        Assert.Equal("черга 3.2", DashboardDataService.PowerQueueText(calendar, "черга 1.1"));
    }

    [Fact]
    public void WithoutTheQueueTheSettingStays()
    {
        Assert.Equal("черга 1.1", DashboardDataService.PowerQueueText(State("off", "{}"), "черга 1.1"));
        Assert.Equal("черга 1.1", DashboardDataService.PowerQueueText(null, "черга 1.1"));
    }

    private static HaState State(string state, string attributes) =>
        new("calendar.test", state, null, null, null, JsonDocument.Parse(attributes).RootElement.Clone());
}
