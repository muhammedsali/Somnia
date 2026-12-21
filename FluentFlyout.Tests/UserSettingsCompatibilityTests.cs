using System.IO;
using System.Xml.Serialization;
using FluentFlyoutWPF.ViewModels;
using Xunit;

namespace FluentFlyout.Tests;

public class UserSettingsCompatibilityTests
{
    [Fact]
    public void Deserialize_ignoresRemovedFlyoutSettings()
    {
        const string legacyXml = """
            <UserSettings>
              <MediaFlyoutEnabled>true</MediaFlyoutEnabled>
              <VolumeControlEnabled>true</VolumeControlEnabled>
              <VolumeFlyoutShortcutEnabled>true</VolumeFlyoutShortcutEnabled>
              <VolumeMixerEnabled>true</VolumeMixerEnabled>
              <TaskbarVisualizerEnabled>true</TaskbarVisualizerEnabled>
              <TaskbarVisualizerPosition>0</TaskbarVisualizerPosition>
              <NextUpEnabled>true</NextUpEnabled>
              <NextUpDuration>4000</NextUpDuration>
              <NextUpAcrylicWindowEnabled>true</NextUpAcrylicWindowEnabled>
              <LockKeysEnabled>true</LockKeysEnabled>
              <LockKeysCapsEnabled>true</LockKeysCapsEnabled>
              <LockKeysNumEnabled>true</LockKeysNumEnabled>
              <LockKeysScrollEnabled>true</LockKeysScrollEnabled>
              <LockKeysPosition>2</LockKeysPosition>
              <LockKeysDuration>4000</LockKeysDuration>
              <LockKeysBoldUI>true</LockKeysBoldUI>
              <LockKeysMonitorPreference>2</LockKeysMonitorPreference>
              <LockKeysAnimated>true</LockKeysAnimated>
              <LockKeysInsertEnabled>true</LockKeysInsertEnabled>
              <LockKeysAcrylicWindowEnabled>true</LockKeysAcrylicWindowEnabled>
              <LastViewedChangelogVersion>2.17.0</LastViewedChangelogVersion>
              <ReviewPromptArmed>true</ReviewPromptArmed>
              <ReviewPromptShown>true</ReviewPromptShown>
              <IsStoreVersion>true</IsStoreVersion>
              <PremiumPrice>4.99</PremiumPrice>
              <PremiumPurchaseAction>purchase</PremiumPurchaseAction>
              <LastUpdateNotificationUnixSeconds>123</LastUpdateNotificationUnixSeconds>
              <ShowUpdateNotifications>false</ShowUpdateNotifications>
              <Uuid>00000000-0000-0000-0000-000000000001</Uuid>
              <SessionId>00000000-0000-0000-0000-000000000002</SessionId>
              <AnonymousTelemetryAllowed>true</AnonymousTelemetryAllowed>
            </UserSettings>
            """;

        var serializer = new XmlSerializer(typeof(UserSettings));
        using var reader = new StringReader(legacyXml);
        var settings = Assert.IsType<UserSettings>(serializer.Deserialize(reader));
        using var writer = new StringWriter();
        serializer.Serialize(writer, settings);

        Assert.True(settings.MediaFlyoutEnabled);
        Assert.DoesNotContain("<VolumeControlEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<VolumeFlyoutShortcutEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<VolumeMixerEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<TaskbarVisualizerEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<TaskbarVisualizerPosition>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<NextUpEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<NextUpDuration>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<NextUpAcrylicWindowEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysCapsEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysNumEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysScrollEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysPosition>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysDuration>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysBoldUI>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysMonitorPreference>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysAnimated>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysInsertEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LockKeysAcrylicWindowEnabled>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LastViewedChangelogVersion>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<ReviewPromptArmed>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<ReviewPromptShown>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<IsStoreVersion>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<PremiumPrice>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<PremiumPurchaseAction>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<LastUpdateNotificationUnixSeconds>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<ShowUpdateNotifications>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<Uuid>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<SessionId>", writer.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("<AnonymousTelemetryAllowed>", writer.ToString(), StringComparison.Ordinal);
    }
}
