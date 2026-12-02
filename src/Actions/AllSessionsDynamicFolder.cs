namespace Loupedeck.AntigravityControllerPlugin.Actions
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Loupedeck.AntigravityControllerPlugin.Helpers;
    using Loupedeck.AntigravityControllerPlugin.Models;
    using Loupedeck.AntigravityControllerPlugin.Services;

    // Single summary tile on the main page that opens a paginated grid of all tracked projects and conversations.
    public class AllSessionsDynamicFolder : PluginDynamicFolder
    {
        private const String SlotPrefix = "slot:";

        private Boolean _isActive;
        private List<Int32> _renderedSlots = new();

        public AllSessionsDynamicFolder()
        {
            this.DisplayName = "All Sessions";
            this.Description = "Live summary of working and waiting agents; press to browse all projects and conversations";
            this.GroupName = "ANTIGRAVITY SESSIONS";

            BrainScannerService.Instance.OnSessionsChanged += this.OnSessionsChanged;
            TileAnimationService.Instance.OnAnimationTick += this.OnAnimationTick;
        }

        private void OnSessionsChanged()
        {
            this.RefreshTile();
            if (!this._isActive)
            {
                return;
            }

            var currentSlots = BrainScannerService.Instance.SlottedSessions.Select(x => x.Slot).ToList();
            if (!currentSlots.SequenceEqual(this._renderedSlots))
            {
                this._renderedSlots = currentSlots;
                this.ButtonActionNamesChanged();
                return;
            }

            foreach (var slot in currentSlots)
            {
                this.CommandImageChanged(SlotPrefix + slot);
            }
        }

        private void OnAnimationTick(Double breath)
        {
            var slotted = BrainScannerService.Instance.SlottedSessions;
            if (slotted.Any(x => x.Session.State == AgentSessionState.Thinking || x.Session.IsWaitingForUser))
            {
                this.RefreshTile();
            }

            if (this._isActive)
            {
                foreach (var (slot, session) in slotted)
                {
                    if (session.State == AgentSessionState.Thinking)
                    {
                        this.CommandImageChanged(SlotPrefix + slot);
                    }
                }
            }
        }

        private void RefreshTile() =>
            this.Plugin?.OnActionImageChanged("#DynamicFolder", "DynamicFolder#" + this.GetType().FullName, false);

        public override Boolean Activate()
        {
            this._isActive = true;
            this._renderedSlots = BrainScannerService.Instance.SlottedSessions.Select(x => x.Slot).ToList();
            this.ButtonActionNamesChanged();
            return base.Activate();
        }

        public override Boolean Deactivate()
        {
            this._isActive = false;
            return base.Deactivate();
        }

        public override PluginDynamicFolderNavigation GetNavigationArea(DeviceType _) => PluginDynamicFolderNavigation.None;

        public override String[] GetButtonPressActionNames(DeviceType deviceType)
        {
            var slots = BrainScannerService.Instance.SlottedSessions.Select(x => x.Slot).ToList();
            this._renderedSlots = slots;

            var names = new List<String>(slots.Count + 1)
            {
                PluginDynamicFolder.NavigateUpActionName
            };
            foreach (var slot in slots)
            {
                names.Add(this.CreateCommandName(SlotPrefix + slot));
            }
            return names.ToArray();
        }

        public override BitmapImage GetButtonImage(PluginImageSize imageSize) =>
            SessionTileRenderer.RenderAllSessionsKey(BrainScannerService.Instance.Sessions, TileAnimationService.Instance.CurrentBreath, imageSize);

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            if (TryParseSlot(actionParameter, out var slot))
            {
                var session = BrainScannerService.Instance.GetSessionForSlot(slot);
                return SessionTileRenderer.RenderSlotTile(slot, session, TileAnimationService.Instance.CurrentBreath, imageSize, isFolder: false);
            }

            return this.GetButtonImage(imageSize);
        }

        public override void RunCommand(String actionParameter)
        {
            if (TryParseSlot(actionParameter, out var slot))
            {
                BrainScannerService.Instance.SelectSlot(slot);
            }
        }

        private static Boolean TryParseSlot(String actionParameter, out Int32 slot)
        {
            slot = 0;
            return !String.IsNullOrEmpty(actionParameter) &&
                   actionParameter.StartsWith(SlotPrefix, StringComparison.Ordinal) &&
                   Int32.TryParse(actionParameter.Substring(SlotPrefix.Length), out slot);
        }
    }
}
