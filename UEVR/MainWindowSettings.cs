using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UEVR {
    sealed class MainWindowSettings : ApplicationSettingsBase {
        [UserScopedSettingAttribute()]
        [DefaultSettingValueAttribute("false")]
        public bool OpenXRRadio {
            get { return (bool)this["OpenXRRadio"]; }
            set { this["OpenXRRadio"] = value; }
        }

        [UserScopedSettingAttribute()]
        [DefaultSettingValueAttribute("true")]
        public bool OpenVRRadio {
            get { return (bool)this["OpenVRRadio"]; }
            set { this["OpenVRRadio"] = value; }
        }

        [UserScopedSettingAttribute()]
        [DefaultSettingValueAttribute("true")]
        public bool NullifyVRPluginsCheckbox {
            get { return (bool)this["NullifyVRPluginsCheckbox"]; }
            set { this["NullifyVRPluginsCheckbox"] = value; }
        }

        // Global, not per game: auto-inject watches every injectable process and
        // uses "a profile directory exists" as the opt-in for each title.
        [UserScopedSettingAttribute()]
        [DefaultSettingValueAttribute("false")]
        public bool AutoInject {
            get { return (bool)this["AutoInject"]; }
            set { this["AutoInject"] = value; }
        }

        [UserScopedSettingAttribute()]
        [DefaultSettingValueAttribute("false")]
        public bool IgnoreFutureVDWarnings {
            get { return (bool)this["IgnoreFutureVDWarnings"]; }
            set { this["IgnoreFutureVDWarnings"] = value; }
        }

        [UserScopedSettingAttribute()]
        [DefaultSettingValueAttribute("true")]
        public bool FocusGameOnInjection
        {
            get { return (bool)this["FocusGameOnInjection"]; }
            set { this["FocusGameOnInjection"] = value; }
        }

        // Global, not per game: -1 leaves every profile's own 3D output mode
        // alone, 0..19 is the output mode index every game uses instead. The
        // backend reads it from frontend_overrides.txt, not from here.
        [UserScopedSettingAttribute()]
        [DefaultSettingValueAttribute("-1")]
        public int OutputModeOverride {
            get { return (int)this["OutputModeOverride"]; }
            set { this["OutputModeOverride"] = value; }
        }
    }
}
