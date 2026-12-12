using System;
using System.Collections.Generic;

namespace Assignment.Models
{
    //Pravila redosleda To-Do stavki
    public static class ToDoOrdering
    {
        // Vraca indeks na koji treba ubaciti novu stavku, odmah iza poslednje stavke istog prioriteta a ispred prve stavke nizeg prioriteta
        public static int GetInsertIndex(IList<ToDoItem> items, int priority)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Priority > priority)
                {
                    return i;
                }
            }

            return items.Count;
        }

        public static void Insert(IList<ToDoItem> items, ToDoItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            items.Insert(GetInsertIndex(items, item.Priority), item);
        }
    }
}
