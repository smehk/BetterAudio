using MixerCore.Extensions;
using MixerCore.UI.Helpers;
using MixerCore.UI.ViewModels;
using MixerCore.Actions.DataModel.Serialization;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace MixerCore.Actions.ViewModel
{
    public class ActionsCategoryViewModel : SettingsCategoryViewModel
    {
        public ActionsCategoryViewModel()
            : base(Properties.Resources.MyActionsText, "\xE950", Properties.Resources.AddonDescriptionText, MixerCoreActionsAddon.Current.Manifest.Id, new ObservableCollection<SettingsPageViewModel>())
        {
            // Get a 'fresh' copy so that we can edit the objects and still go back later.
            var actions = MixerCoreActionsAddon.Current.Actions;
            MixerCoreActionsAddon.Current.Actions = MixerCoreActionsAddon.Current.Actions;

            Pages.AddRange(actions.Select(a => new MixerCoreActionViewModel(this, a)));
            Pages.Add(new ImportExportPageViewModel(this));

            Toolbar = new ToolbarItemViewModel[] { new ToolbarItemViewModel{
                Command = new RelayCommand(() =>
                {
                    var vm = new MixerCoreActionViewModel(this, new MixerCoreAction { DisplayName = Properties.Resources.NewActionText });
                    vm.IsWorkSaved = false;
                    vm.IsPersisted = false;

                    vm.PropertyChanged += (_, e) =>
                    {
                        if (e.PropertyName == nameof(vm.IsSelected) &&
                            vm.IsSelected && !Pages.Contains(vm))
                        {
                            Pages.Insert(0, vm);
                        }
                    };

                    Selected = vm;
                }),
                DisplayName = Properties.Resources.NewActionText,
                Glyph = "\xE948",
                GlyphFontSize = 15,
            } };

            if (Pages.Count == 2)
            {
                Toolbar[0].Command.Execute(null);
            }
        }

        internal void ReloadSavedPages()
        {
            foreach (var item in Pages.Where(p => p is MixerCoreActionViewModel).ToList())
            {
                Pages.Remove(item);
            }

            Pages.InsertRange(0, new System.Collections.ObjectModel.ObservableCollection<SettingsPageViewModel>(MixerCoreActionsAddon.Current.Actions.Select(a => new MixerCoreActionViewModel(this, a))));
            Selected = Pages[0];
        }

        public void Delete(MixerCoreActionViewModel MixerCoreActionViewModel, bool promptOverride = false)
        {
            Action doRemove = () =>
            {
                var actions = MixerCoreActionsAddon.Current.Actions.ToList();
                if (actions.Any(a => a.Id == MixerCoreActionViewModel.Id))
                {
                    actions.Remove(item => item.Id == MixerCoreActionViewModel.Id);
                }
                MixerCoreActionsAddon.Current.Actions = actions.ToArray();

                if (Pages.Any(a => a == MixerCoreActionViewModel))
                {
                    Pages.Remove(MixerCoreActionViewModel);
                }
            };

            if (MixerCoreActionViewModel.IsPersisted && !promptOverride)
            {
                _parent.ShowDialog(Properties.Resources.DeleteActionDialogTitle, Properties.Resources.DeleteActionDialogText,
                    Properties.Resources.DeleteActionDialogYesText, Properties.Resources.DeleteActionDialogNoText, doRemove, () => { });
            }
            else
            {
                doRemove();
            }
        }

        public void Save(MixerCoreActionViewModel MixerCoreActionViewModel)
        {
            var actions = MixerCoreActionsAddon.Current.Actions.ToList();
            if (actions.Any(a => a.Id == MixerCoreActionViewModel.Id))
            {
                actions.Remove(item => item.Id == MixerCoreActionViewModel.Id);
            }
            actions.Insert(0, MixerCoreActionViewModel.GetAction());
            MixerCoreActionsAddon.Current.Actions = actions.ToArray();
            MixerCoreActionViewModel.IsWorkSaved = true;

            if (Pages.Any(a => a == MixerCoreActionViewModel))
            {
                Pages.Remove(MixerCoreActionViewModel);
            }
            Pages.Insert(0, MixerCoreActionViewModel);
            Selected = Pages[0];
        }

        public void CompleteNavigation(NavigationCookie cookie)
        {
            _parent.CompleteNavigation(cookie);
        }
    }
}
