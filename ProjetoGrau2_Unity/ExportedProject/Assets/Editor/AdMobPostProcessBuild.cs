#if UNITY_IOS
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace GrauGame.Editor
{
    /// <summary>
    /// Ensures iOS Xcode builds always contain GADApplicationIdentifier, NSUserTrackingUsageDescription,
    /// Google SKAdNetworkItems, and a valid CocoaPods Podfile for Google-Mobile-Ads-SDK + GoogleUserMessagingPlatform.
    /// </summary>
    public class AdMobPostProcessBuild : IPostprocessBuildWithReport
    {
        public int callbackOrder => 99;

        private static readonly string[] GoogleSkAdNetworkIds =
        {
            "cstr6suwn9.skadnetwork",
            "4fzdc2evr5.skadnetwork",
            "2fnua5tdw4.skadnetwork",
            "ydx93a7ass.skadnetwork",
            "p78axxw29g.skadnetwork",
            "v72qych5uu.skadnetwork",
            "ludvb6z3bs.skadnetwork",
            "cp8zw746q7.skadnetwork",
            "3sh42y64q3.skadnetwork",
            "c6k4g5qg8m.skadnetwork",
            "s39g8k73mm.skadnetwork",
            "3qy4746246.skadnetwork",
            "hs6bdukanm.skadnetwork",
            "mlmmfzh3r3.skadnetwork",
            "v4nxqhlyqp.skadnetwork",
            "wzmmz9fp6w.skadnetwork",
            "su67r6k2v3.skadnetwork",
            "yclnxrl5pm.skadnetwork",
            "t38b2kh725.skadnetwork",
            "7ug5zh24hu.skadnetwork",
            "gta9lk7p23.skadnetwork",
            "vutu7akeur.skadnetwork",
            "y5ghdn5j9k.skadnetwork",
            "v9wttpbfk9.skadnetwork",
            "n38lu8286q.skadnetwork",
            "47vhws6wlr.skadnetwork",
            "kbd757ywx3.skadnetwork",
            "9t245vhmpl.skadnetwork",
            "a2p9lx4jpn.skadnetwork",
            "22mmun2rn5.skadnetwork",
            "44jx6755aq.skadnetwork",
            "k674qkevps.skadnetwork",
            "4468km3ulz.skadnetwork",
            "2u9pt9hc89.skadnetwork",
            "8s468mfl3y.skadnetwork",
            "klf5c3l5u5.skadnetwork",
            "ppxm28t8ap.skadnetwork",
            "kbmxgpxpgc.skadnetwork",
            "uw77j35x4d.skadnetwork",
            "578prtvx9j.skadnetwork",
            "4dzt52r2t5.skadnetwork",
            "tl55sbb4fm.skadnetwork",
            "e5fvkxwrpn.skadnetwork",
            "8c4e2ghe7u.skadnetwork",
            "3rd42ekr43.skadnetwork",
            "97r2b46745.skadnetwork",
            "3qcr597p9d.skadnetwork"
        };

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS)
                return;

            string buildPath = report.summary.outputPath;
            var config = Resources.Load<AdMobConfig>("AdMobConfig");

            string iosAppId = Environment.GetEnvironmentVariable("ADMOB_IOS_APP_ID");
            if (string.IsNullOrWhiteSpace(iosAppId))
                iosAppId = config != null ? config.iosAppId : "ca-app-pub-6687779687898901~4614195981";

            string trackingDesc = config != null && !string.IsNullOrWhiteSpace(config.iosTrackingUsageDescription)
                ? config.iosTrackingUsageDescription
                : "This identifier will be used to deliver personalized ads to you.";

            PatchInfoPlist(buildPath, iosAppId, trackingDesc);
            LinkAttFrameworkAndPatchController(buildPath);
            EnsurePodfile(buildPath);
        }

        private static void LinkAttFrameworkAndPatchController(string buildPath)
        {
            string pbxPath = PBXProject.GetPBXProjectPath(buildPath);
            if (File.Exists(pbxPath))
            {
                var pbx = new PBXProject();
                pbx.ReadFromFile(pbxPath);
                string frameworkTarget = pbx.GetUnityFrameworkTargetGuid();
                pbx.AddFrameworkToProject(frameworkTarget, "AppTrackingTransparency.framework", true);
                pbx.WriteToFile(pbxPath);
            }

            string uacPath = Path.Combine(buildPath, "Classes", "UnityAppController.mm");
            if (File.Exists(uacPath))
            {
                string src = File.ReadAllText(uacPath);
                if (!src.Contains("requestTrackingAuthorizationWithCompletionHandler"))
                {
                    const string impAnchor = "#import <GameController/GameController.h>";
                    if (src.Contains(impAnchor))
                        src = src.Replace(impAnchor, impAnchor + "\n#import <AppTrackingTransparency/AppTrackingTransparency.h>");

                    const string actAnchor = "    _didResignActive = false;\n}";
                    const string attBlock =
@"    if (@available(iOS 14.5, *))
    {
        static BOOL sAttPromptInFlight = NO;
        if (!sAttPromptInFlight && [ATTrackingManager trackingAuthorizationStatus] == ATTrackingManagerAuthorizationStatusNotDetermined)
        {
            sAttPromptInFlight = YES;
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(1.5 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                if ([ATTrackingManager trackingAuthorizationStatus] == ATTrackingManagerAuthorizationStatusNotDetermined)
                {
                    [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
                        ::printf(""[ATT] Tracking authorization status: %lu\n"", (unsigned long)status);
                        sAttPromptInFlight = NO;
                    }];
                }
                else
                {
                    sAttPromptInFlight = NO;
                }
            });
        }
    }

";
                    if (src.Contains(actAnchor))
                    {
                        src = src.Replace(actAnchor, attBlock + actAnchor);
                        File.WriteAllText(uacPath, src);
                        Debug.Log("[AdMobPostProcessBuild] Injected native iOS ATT request into UnityAppController.mm.");
                    }
                }
            }
        }

        private static void PatchInfoPlist(string buildPath, string iosAppId, string trackingDesc)
        {
            string plistPath = Path.Combine(buildPath, "Info.plist");
            if (!File.Exists(plistPath))
            {
                Debug.LogWarning("[AdMobPostProcessBuild] Info.plist not found at " + plistPath);
                return;
            }

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            PlistElementDict root = plist.root;

            root.SetString("GADApplicationIdentifier", iosAppId);
            root.SetString("NSUserTrackingUsageDescription", trackingDesc);

            PlistElementArray skArray = root.values.ContainsKey("SKAdNetworkItems")
                ? root["SKAdNetworkItems"].AsArray()
                : root.CreateArray("SKAdNetworkItems");

            foreach (string id in GoogleSkAdNetworkIds)
            {
                bool exists = false;
                foreach (var item in skArray.values)
                {
                    var dict = item.AsDict();
                    if (dict != null && dict.values.ContainsKey("SKAdNetworkIdentifier") &&
                        dict["SKAdNetworkIdentifier"].AsString() == id)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    var dict = skArray.AddDict();
                    dict.SetString("SKAdNetworkIdentifier", id);
                }
            }

            plist.WriteToFile(plistPath);
            Debug.Log($"[AdMobPostProcessBuild] Patched Info.plist with GADApplicationIdentifier={iosAppId}, ATT string, and {GoogleSkAdNetworkIds.Length} SKAdNetwork IDs.");
        }

        private static void EnsurePodfile(string buildPath)
        {
            string podfilePath = Path.Combine(buildPath, "Podfile");
            if (File.Exists(podfilePath))
            {
                string existing = File.ReadAllText(podfilePath);
                if (existing.Contains("Google-Mobile-Ads-SDK") && existing.Contains("GoogleUserMessagingPlatform"))
                {
                    Debug.Log("[AdMobPostProcessBuild] EDM4U already generated Podfile with AdMob + UMP pods.");
                    return;
                }
            }

            string podfile =
@"source 'https://cdn.cocoapods.org/'
platform :ios, '15.0'

target 'UnityFramework' do
  pod 'Google-Mobile-Ads-SDK', '~> 13.13'
  pod 'GoogleUserMessagingPlatform', '3.1.0'
end

target 'Unity-iPhone' do
end

use_frameworks! :linkage => :static

post_install do |installer|
  installer.pods_project.targets.each do |target|
    target.build_configurations.each do |config|
      config.build_settings['IPHONEOS_DEPLOYMENT_TARGET'] = '15.0'
      if target.respond_to?(:product_type) && target.product_type == 'com.apple.product-type.bundle'
        config.build_settings['CODE_SIGNING_ALLOWED'] = 'NO'
      end
    end
  end
end
";
            File.WriteAllText(podfilePath, podfile);
            Debug.Log("[AdMobPostProcessBuild] Wrote iOS Podfile with Google-Mobile-Ads-SDK (~> 13.13) and GoogleUserMessagingPlatform (3.1.0).");
        }
    }
}
#endif
