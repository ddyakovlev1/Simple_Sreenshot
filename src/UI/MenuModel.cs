using System.Collections.Generic;

namespace SimpleScreenshot.UI
{
    internal enum MenuAction
    {
        Capture,
        Settings,
        Exit
    }

    internal sealed class MenuItemModel
    {
        public string Text;
        public bool Separator;
        public MenuAction Action;
    }

    internal static class MenuModel
    {
        public static IReadOnlyList<MenuItemModel> Build()
        {
            List<MenuItemModel> items = new List<MenuItemModel>();
            items.Add(new MenuItemModel { Text = "Сделать снимок", Action = MenuAction.Capture });
            items.Add(new MenuItemModel { Separator = true });
            items.Add(new MenuItemModel { Text = "Настройки…", Action = MenuAction.Settings });
            items.Add(new MenuItemModel { Separator = true });
            items.Add(new MenuItemModel { Text = "Выход", Action = MenuAction.Exit });
            return items;
        }
    }
}
