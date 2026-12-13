using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Lumen.Core;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private void ShowLibrarySearch(string initial)
        {
            int grade = game.Profile.Grade;
            Open("Katalóg knižnice", "");
            FeaturePanel = "library-search";
            SetStudyBack(ShowSchoolStudy);
            var query = Input(body, "Názov kapitoly alebo predmet · " + CurriculumLabels.Grade(grade), initial, false, 64);
            var status = CompactLabel(body, "", 16, Muted);
            var results = new List<(GameObject Button, string Keywords)>();
            foreach (var section in game.Catalog.Sections.Concat(game.SchoolSections))
            {
                string subject = CurriculumLabels.MathTopics.Contains(section.Subject) ? "Matematika · " + section.Name : section.Name;
                foreach (var chapter in game.LessonsFor(grade, section.Subject))
                {
                    var button = CompactButton(body, chapter.Title, () =>
                    {
                        string savedQuery = query.text;
                        ShowLessonWithReturn(chapter, () => ShowLibrarySearch(savedQuery));
                    }, Cream);
                    results.Add((button.gameObject, LibrarySearchKey(chapter.Title + " " + subject)));
                }
            }
            void Filter(string value)
            {
                string[] words = LibrarySearchKey(value).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                int found = 0;
                foreach (var result in results)
                {
                    bool show = words.Length > 0 && Array.TrueForAll(words, word =>
                        result.Keywords.IndexOf(word, StringComparison.Ordinal) >= 0);
                    result.Button.SetActive(show);
                    if (show) found++;
                }
                status.text = words.Length == 0 ? "Skús „zlomky“ alebo „chémia“."
                    : found == 0 ? "Skús kratší názov alebo iný predmet." : "Nájdené kapitoly · " + found;
            }
            query.onValueChanged.AddListener(Filter);
            Filter(initial);
            ApplyViewportLayout(true);
        }

        private static string LibrarySearchKey(string text)
        {
            // Unity Web builds can omit collation tables. Handle both keyboard and pasted accents here.
            var key = new StringBuilder(text?.Length ?? 0);
            foreach (char c in text ?? string.Empty)
            {
                if (c >= '\u0300' && c <= '\u036F') continue;
                key.Append(c switch
                {
                    'Á' or 'á' or 'Ä' or 'ä' => 'a',
                    'Č' or 'č' => 'c',
                    'Ď' or 'ď' => 'd',
                    'É' or 'é' or 'Ě' or 'ě' => 'e',
                    'Í' or 'í' => 'i',
                    'Ĺ' or 'ĺ' or 'Ľ' or 'ľ' => 'l',
                    'Ň' or 'ň' => 'n',
                    'Ó' or 'ó' or 'Ô' or 'ô' => 'o',
                    'Ŕ' or 'ŕ' or 'Ř' or 'ř' => 'r',
                    'Š' or 'š' => 's',
                    'Ť' or 'ť' => 't',
                    'Ú' or 'ú' or 'Ů' or 'ů' => 'u',
                    'Ý' or 'ý' => 'y',
                    'Ž' or 'ž' => 'z',
                    >= 'A' and <= 'Z' => (char)(c + ('a' - 'A')),
                    _ => c
                });
            }
            return key.ToString();
        }
    }
}
