using System;
using System.Collections;
using System.Linq;
using Lumen.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private static readonly Color BookPaper = new Color(.985f, .961f, .89f);
        private static readonly Color BookInk = new Color(.13f, .23f, .25f);
        private static readonly Color BookCaption = new Color(.32f, .39f, .37f);
        private static readonly Color BookCloth = new Color(.095f, .235f, .24f);
        private static readonly Color BookCover = new Color(.155f, .335f, .332f);
        private static readonly Color BookRule = new Color(.69f, .51f, .29f, .8f);
        private static readonly Color BookFoil = new Color(.89f, .75f, .48f);
        private static readonly Color BookVerso = new Color(.87f, .80f, .65f);
        private string bookPreferenceScope;

        private sealed class BookView
        {
            public Lesson Lesson;
            public LessonBookPage[] Pages;
            public int[] Choices;
            public UnityEngine.UI.Image Deck;
            public RectTransform Cover, StackEdge, Spine, Contents, StudyActions;
            public Color Accent;
            public LumenScrollRect Scroll;
            public Text Number;
            public UnityEngine.UI.Button Previous, IndexButton, Next;
            public Action JourneyAnswered;
            public string ClassroomKey;
            public Font TitleFont;
            public BookLeaf Current, Turning;
            public int Index;
            public float PaperStart, ReadingScroll = 1;
        }

        private sealed class BookLeaf
        {
            public int Index;
            public UnityEngine.UI.Image Paper, Shadow;
            public CanvasGroup TextGroup;
            public RectTransform Content;
            public Text Feedback;
            public UnityEngine.UI.Button[] Choices;
            public UnityEngine.UI.Button Retry;
            public AudioSource ExampleVoice;
        }

        private string BookPreference(string key)
        {
            bookPreferenceScope ??= Hash128.Compute(ProfileStore.SavePath).ToString();
            return "numerion-reading-" + bookPreferenceScope + "-" + key;
        }

        private Lesson MostRecentBook(int grade)
        {
            if (!Application.isPlaying) return null;
            string lessonId = PlayerPrefs.GetString(BookPreference("grade-" + grade));
            if (string.IsNullOrEmpty(lessonId)) return null;

            foreach (var section in game.Catalog.Sections.Concat(game.SchoolSections))
                foreach (var lesson in game.LessonsFor(grade, section.Subject))
                    if (lesson.Id == lessonId) return lesson;
            return null;
        }

        private int RestoreBookPosition(BookView view)
        {
            if (!Application.isPlaying) return 0;
            string cursor = PlayerPrefs.GetString(BookPreference("chapter-" + view.ClassroomKey + view.Lesson.Id));
            int separator = cursor.LastIndexOf('\n');
            if (separator < 0 || !int.TryParse(cursor.Substring(separator + 1), out int remaining)) return 0;

            string section = cursor.Substring(0, separator);
            int lastMatch = 0;
            for (int i = 0; i < view.Pages.Length; i++)
            {
                if (view.Pages[i].Label != section) continue;
                lastMatch = i;
                if (remaining-- <= 0) break;
            }
            return lastMatch;
        }

        private void RememberBookPosition(BookView view)
        {
            if (!Application.isPlaying) return;
            string section = view.Pages[view.Index].Label;
            int ordinal = 0;
            for (int i = 0; i < view.Index; i++)
                if (view.Pages[i].Label == section) ordinal++;
            PlayerPrefs.SetString(BookPreference("chapter-" + view.ClassroomKey + view.Lesson.Id), section + "\n" + ordinal);
            if (view.ClassroomKey == null)
                PlayerPrefs.SetString(BookPreference("grade-" + view.Lesson.Grade), view.Lesson.Id);
            PlayerPrefs.Save();
        }

        private void BuildTextbook(Lesson lesson, bool firstJourney, LessonBookPage[] classroomPages = null)
        {
            var pages = classroomPages ?? game.LessonPages(lesson);
            if (pages == null || pages.Length == 0)
            {
                CompactLabel(body, "Táto kapitola zatiaľ nemá strany.", 18, Muted);
                return;
            }

            game.Audio?.OpenBook();
            var view = new BookView
            {
                Lesson = lesson,
                Pages = pages,
                ClassroomKey = classroomPages == null ? null : "class-" + classBook.Fingerprint + "-",
                Choices = new int[pages.Length],
                Scroll = body.GetComponentInParent<LumenScrollRect>(),
                TitleFont = Resources.Load<Font>("Fonts/CormorantSC-SemiBold") ?? headingFont,
                Accent = StudySubjectAccent(lesson.Subject),
            };
            var identity = CompactLabel(body, CurriculumLabels.Grade(lesson.Grade) + "  ·  " + game.TopicName(lesson.Subject), 15, Muted);
            identity.name = "Textbook topic and grade";
            var chapter = CompactLabel(body, lesson.Title, 22, Ink);
            chapter.name = "Textbook chapter title";
            view.Deck = ImageNode("Textbook binding", body, BookCloth);
            view.Index = RestoreBookPosition(view);
            Array.Fill(view.Choices, -1);
            view.Deck.gameObject.AddComponent<RectMask2D>();
            SetHeight(view.Deck.rectTransform, 340);

            view.Cover = BookLayer("Inside cover", view.Deck.transform, BookCover).rectTransform;
            DrawBookFrame(view.Cover, 8, new Color(BookFoil.r, BookFoil.g, BookFoil.b, .66f));
            var seal = new GameObject("Academy compass emboss", typeof(RectTransform), typeof(LumenBookCompass));
            seal.transform.SetParent(view.Cover, false);
            var compass = seal.GetComponent<LumenBookCompass>();
            compass.color = new Color(BookFoil.r, BookFoil.g, BookFoil.b, .58f);
            compass.raycastTarget = false;
            Anchor(compass.rectTransform, new Vector2(.5f, .27f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(95, 95));
            var copy = BookLayer("Cover title", view.Cover, Color.clear).rectTransform;
            Stretch(copy, Vector2.zero, Vector2.one);
            var coverText = Stack(copy, 19, 9);
            var mark = CompactLabel(coverText, game.TopicName(lesson.Subject), 15, BookFoil);
            mark.font = ChooseFont(mark.text, view.TitleFont);
            Rule(coverText, BookFoil);
            var coverTitle = CompactLabel(coverText, lesson.Title, 24, BookPaper);
            coverTitle.font = ChooseFont(coverTitle.text, view.TitleFont);

            view.StackEdge = BookLayer("Page edges", view.Deck.transform, new Color(.82f, .72f, .53f)).rectTransform;
            view.Spine = BookLayer("Spine shadow", view.Deck.transform, new Color(.05f, .13f, .14f, .70f)).rectTransform;
            view.Current = BuildBookLeaf(view, view.Index);
            view.Contents = BuildBookContents(view);
            view.Contents.gameObject.SetActive(false);
            view.StudyActions = BuildBookStudyActions(view, body);
            if (firstJourney && game.FirstJourneyNeedsLibrary) AddJourneyBookAction(view);

            // The pager is outside the scroll view, so it stays reachable on short screens.
            var pager = CSSRow(modalPanel, MinimumTargetSize, true);
            pager.name = "Textbook page controls";
            view.Previous = CompactButton(pager, "‹ Späť", () => TurnBookPage(view, -1), Lavender, 16);
            view.Previous.name = "Textbook previous page";
            ButtonText(view.Previous).alignment = TextAnchor.MiddleCenter;
            view.IndexButton = CompactButton(pager, "Obsah", () => ShowBookContents(view, !view.Contents.gameObject.activeSelf), Lavender, 16);
            view.IndexButton.name = "Textbook contents toggle";
            ButtonText(view.IndexButton).alignment = TextAnchor.MiddleCenter;
            view.Number = CompactLabel(pager, "", 16, Ink);
            view.Number.name = "Textbook page number";
            view.Number.alignment = TextAnchor.MiddleCenter;
            SetWidth(view.Number.rectTransform, 58);
            view.Next = CompactButton(pager, "Ďalej ›", () => TurnBookPage(view, 1), Lime, 16);
            view.Next.name = "Textbook next page";
            ButtonText(view.Next).alignment = TextAnchor.MiddleCenter;
            modal.GetComponent<LumenModalFocus>()?.Configure(view.Next.transform);
            RefreshBookPager(view);
            RememberBookPosition(view);

            var input = view.Deck.gameObject.AddComponent<LumenBookGestures>();
            input.Configure(view.Scroll, canvas, direction => TurnBookPage(view, direction), width => LayoutBook(view, width));
        }

        private void AddJourneyBookAction(BookView view)
        {
            int check = Array.FindIndex(view.Pages, page => page.Options != null && page.Options.Length > 0);
            bool reviewed = false;
            var action = CompactButton(modalPanel, check >= 0 ? "Ukázať otázku v učebnici" : "Prečítal som kapitolu", () =>
            {
                if (reviewed) GuideCurrentFirstJourney();
                else if (check < 0) view.JourneyAnswered?.Invoke();
                else
                {
                    if (view.Turning != null) return;
                    if (view.Contents.gameObject.activeSelf) ShowBookContents(view, false);
                    if (!GoToBookPage(view, check)) ScrollBook(view, 1);
                }
            }, Lime, 17);
            view.JourneyAnswered = () =>
            {
                if (!game.RecordFirstJourneyLibraryReviewed()) return;
                reviewed = true;
                Put(ButtonText(action), "Cesta do obchodu");
                view.JourneyAnswered = null;
            };
        }

        private RectTransform BuildBookContents(BookView view)
        {
            var contents = CompactCard(body, Cream);
            contents.name = "Textbook contents";
            CompactLabel(contents, "Obsah kapitoly", 20, Ink);
            for (int first = 0; first < view.Pages.Length;)
            {
                string section = view.Pages[first].Label;
                int last = first;
                while (last + 1 < view.Pages.Length && view.Pages[last + 1].Label == section) last++;
                int page = first;
                string range = first == last ? (first + 1).ToString() : (first + 1) + "–" + (last + 1);
                string title = string.IsNullOrWhiteSpace(section) ? view.Pages[first].Title : section;
                var link = CompactButton(contents, title + "  ·  " + range, () =>
                {
                    ShowBookContents(view, false);
                    GoToBookPage(view, page);
                    EventSystem.current?.SetSelectedGameObject(view.Next.interactable ?
                        view.Next.gameObject : view.IndexButton.gameObject);
                }, Lavender, 17);
                link.name = "Textbook section " + first;
                first = last + 1;
            }
            return contents;
        }

        private void ShowBookContents(BookView view, bool show)
        {
            if (view.Turning != null) return;
            if (show) view.ReadingScroll = view.Scroll.verticalNormalizedPosition;
            view.Deck.gameObject.SetActive(!show);
            view.Contents.gameObject.SetActive(show);
            RefreshBookPager(view);
            ScrollBook(view, show ? 1 : view.ReadingScroll);
            var events = EventSystem.current;
            if (show && events?.currentSelectedGameObject == view.IndexButton.gameObject)
                view.Contents.GetComponentInChildren<UnityEngine.UI.Button>()?.Select();
        }

        private BookLeaf BuildBookLeaf(BookView view, int index)
        {
            var page = view.Pages[index];
            var paper = BookLayer("Textbook sheet " + (index + 1), view.Deck.transform, BookPaper);
            DrawBookFrame(paper.rectTransform, 7, new Color(BookRule.r, BookRule.g, BookRule.b, .36f));
            var tab = BookLayer("Subject tab", paper.transform, Color.Lerp(view.Accent, BookCover, .5f)).rectTransform;
            Anchor(tab, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, 0), new Vector2(24, 9));
            var shadow = BookLayer("Page fold shadow", paper.transform, new Color(.13f, .22f, .20f, .12f));
            Stretch(shadow.rectTransform, Vector2.zero, new Vector2(0, 1));
            shadow.rectTransform.offsetMax = new Vector2(10, 0);
            var content = new GameObject("Page content", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            content.SetParent(paper.transform, false);
            Stretch(content, Vector2.zero, Vector2.one);
            Stack(content, 20, 8);
            var leaf = new BookLeaf { Index = index, Paper = paper, Shadow = shadow, Content = content,
                TextGroup = content.GetComponent<CanvasGroup>(), Choices = Array.Empty<UnityEngine.UI.Button>() };

            if (!string.IsNullOrWhiteSpace(page.Label))
                CompactLabel(content, page.Label, 15, BookCaption);
            var heading = CompactLabel(content, StudyNotation(page.Title), 30, BookInk);
            heading.font = ChooseFont(heading.text, view.TitleFont);
            Rule(content, BookRule);
            if (view.ClassroomKey == null && view.Lesson.Id == "lesson-g7-s0" &&
                page.Label == "Riešený príklad" && page.Text.StartsWith("1/3 + 1/6\n", StringComparison.Ordinal))
                BuildSixthsExample(view, leaf);
            if (!string.IsNullOrWhiteSpace(page.Text))
            {
                var text = CompactLabel(content, StudyNotation(page.Text), 22, BookInk);
                text.font = ChooseFont(text.text, font);
                text.alignment = TextAnchor.UpperLeft;
                text.lineSpacing = 1.16f;
            }

            if (page.Options != null && page.Options.Length > 0)
            {
                leaf.Choices = new UnityEngine.UI.Button[page.Options.Length];
                for (int option = 0; option < leaf.Choices.Length; option++)
                {
                    int choice = option;
                    var button = CompactButton(content, ((char)('A' + option)) + "   " + StudyNotation(page.Options[option]),
                        () => AnswerBookPage(view, leaf, choice), new Color(.88f, .91f, .855f), 18);
                    ButtonText(button).color = BookInk;
                    var buttonColors = button.colors;
                    buttonColors.disabledColor = Color.white;
                    button.colors = buttonColors;
                    leaf.Choices[option] = button;
                }
                leaf.Feedback = CompactLabel(content, "", 19, BookInk);
                leaf.Retry = CompactButton(content, "Skúsiť úlohu znova", () =>
                {
                    if (view.Current != leaf || view.Turning != null) return;
                    view.Choices[leaf.Index] = -1;
                    UpdateBookAnswer(view, leaf);
                    LayoutBook(view, view.Deck.rectTransform.rect.width);
                    leaf.Choices[0].Select();
                }, new Color(.88f, .91f, .855f), 17);
                ButtonText(leaf.Retry).color = BookInk;
                UpdateBookAnswer(view, leaf);
            }
            PlaceBookLeaf(view, leaf);
            return leaf;
        }

        private static readonly string[] SixthsCaptions = {
            "1. Celok rozdelíme na šesť rovnakých dielov.",
            "2. Jedna tretina zaberá dva diely: 1/3 = 2/6.",
            "3. Pridáme jeden diel: 2/6 + 1/6 = 3/6 = 1/2."
        };

        private static readonly string[] SixthsVoices = {
            "Audio/lesson-sixths-one", "Audio/lesson-sixths-two", "Audio/lesson-sixths-three"
        };

        private void BuildSixthsExample(BookView view, BookLeaf leaf)
        {
            int step = 0;
            var strip = BookLayer("Six equal parts", leaf.Content, BookInk).rectTransform;
            SetHeight(strip, 34);
            var pieces = new Image[6];
            var empty = new Color(.87f, .85f, .77f);
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = BookLayer("Sixth " + (i + 1), strip, empty);
                InsetBookLayer(pieces[i].rectTransform, i / 6f, (i + 1) / 6f, new Vector2(1, 2), new Vector2(-1, -2));
            }
            var caption = CompactLabel(leaf.Content, SixthsCaptions[0], 18, BookInk);
            var controls = CSSRow(leaf.Content, MinimumTargetSize);
            var voice = strip.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0;
            leaf.ExampleVoice = voice;
            Button advance = null;
            advance = CompactButton(controls, "Ďalší krok", () =>
            {
                if (view.Current != leaf || view.Turning != null) return;
                voice.Stop();
                step = (step + 1) % SixthsCaptions.Length;
                game.Audio?.IllustrateSixths(step);
                for (int i = 0; i < pieces.Length; i++)
                {
                    var tint = empty;
                    if (step >= 1 && i < 2) tint = BookCover;
                    if (step == 2 && i == 2) tint = BookRule;
                    pieces[i].color = tint;
                }
                Put(caption, SixthsCaptions[step]);
                Put(ButtonText(advance), step == 2 ? "Od začiatku" : "Ďalší krok");
                LayoutBook(view, view.Deck.rectTransform.rect.width);
            }, Lavender, 17);
            CompactButton(controls, "Vypočuť krok", () =>
            {
                if (view.Current != leaf || view.Turning != null) return;
                game.Audio?.ReadBookStep(voice, SixthsVoices[step]);
            }, Cream, 17);
        }

        private void AnswerBookPage(BookView view, BookLeaf leaf, int choice)
        {
            if (view.Current != leaf || view.Turning != null || view.Choices[leaf.Index] >= 0) return;
            view.Choices[leaf.Index] = choice;
            UpdateBookAnswer(view, leaf);
            LayoutBook(view, view.Deck.rectTransform.rect.width);
            RevealBookFeedback(view, leaf.Feedback.rectTransform);
            bool correct = choice == view.Pages[leaf.Index].CorrectOption;
            game.Audio?.Answer(correct);
            if (correct) view.JourneyAnswered?.Invoke();
            var events = EventSystem.current;
            if (events && events.currentSelectedGameObject == leaf.Choices[choice].gameObject)
                (correct ? (view.Next.interactable ? view.Next : view.IndexButton) : leaf.Retry).Select();
        }

        private void UpdateBookAnswer(BookView view, BookLeaf leaf)
        {
            if (!leaf.Feedback) return;
            var page = view.Pages[leaf.Index];
            int answer = view.Choices[leaf.Index];
            bool answered = answer >= 0;
            leaf.Feedback.gameObject.SetActive(answered);
            bool correct = answer == page.CorrectOption;
            leaf.Retry.gameObject.SetActive(answered && !correct);
            for (int i = 0; i < leaf.Choices.Length; i++)
            {
                var choice = leaf.Choices[i];
                choice.interactable = !answered;
                if (answered && (i == page.CorrectOption || i == answer))
                {
                    string indicator = i == page.CorrectOption ? "✓" : "×";
                    Put(ButtonText(choice), indicator + "  " + (char)('A' + i) + "   " + StudyNotation(page.Options[i]));
                    choice.GetComponent<Image>().color = i == page.CorrectOption
                        ? new Color(.79f, .89f, .77f)
                        : new Color(.95f, .81f, .74f);
                }
                else if (!answered)
                {
                    Put(ButtonText(choice), ((char)('A' + i)) + "   " + StudyNotation(page.Options[i]));
                    choice.GetComponent<Image>().color = new Color(.88f, .91f, .855f);
                }
            }
            if (!answered) return;
            string result = correct ? "Správne." : "Správna možnosť je " + (char)('A' + page.CorrectOption) + ".";
            if (!string.IsNullOrWhiteSpace(page.Answer)) result += "\n" + StudyNotation(page.Answer);
            Put(leaf.Feedback, result);
        }

        private bool TurnBookPage(BookView view, int direction)
            => GoToBookPage(view, view.Index + direction);

        private bool GoToBookPage(BookView view, int next)
        {
            if (!view.Deck || !view.Deck.gameObject.activeInHierarchy || view.Turning != null ||
                next == view.Index || next < 0 || next >= view.Pages.Length) return false;

            var previous = view.Current;
            if (previous.ExampleVoice) previous.ExampleVoice.Stop();
            int direction = next > view.Index ? 1 : -1;
            game.Audio?.TurnBookPage(direction);
            view.Index = next;
            view.Current = BuildBookLeaf(view, next);
            view.Current.Paper.transform.SetSiblingIndex(previous.Paper.transform.GetSiblingIndex());
            if (game.Save.Options.ReduceMotion || !Application.isPlaying)
            {
                previous.Paper.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(previous.Paper.gameObject);
                else DestroyImmediate(previous.Paper.gameObject);
                FinishBookTurn(view);
            }
            else
            {
                view.Turning = previous;
                previous.TextGroup.blocksRaycasts = view.Current.TextGroup.blocksRaycasts = false;
                previous.TextGroup.interactable = view.Current.TextGroup.interactable = false;
                RefreshBookPager(view);
                LayoutBook(view, view.Deck.rectTransform.rect.width);
                StartCoroutine(AnimateBookTurn(view, direction));
            }
            return true;
        }

        private IEnumerator AnimateBookTurn(BookView view, int direction)
        {
            const float duration = .38f;
            var previous = view.Turning;
            var rect = previous.Paper.rectTransform;
            rect.pivot = new Vector2(direction > 0 ? 0 : 1, .5f);
            PlaceBookLeaf(view, previous);
            float elapsed = 0;
            while (elapsed < duration)
            {
                if (!view.Deck || !view.Deck.gameObject.activeInHierarchy || !rect) yield break;
                float t = Mathf.Clamp01(elapsed / duration);
                float angle = Mathf.SmoothStep(0, Mathf.PI, t);
                float facing = Mathf.Cos(angle);
                float curl = Mathf.Sin(angle);
                // Show the reverse side after the leaf crosses its binding.
                if (facing >= 0)
                {
                    rect.localScale = new Vector3(Mathf.Max(.012f, facing), 1, 1);
                    previous.TextGroup.alpha = 1 - .78f * curl;
                    previous.Paper.color = Color.Lerp(BookPaper, BookVerso, .8f * curl);
                }
                else
                {
                    previous.TextGroup.alpha = 0;
                    rect.localScale = new Vector3(Mathf.Min(-.012f, facing * .42f), 1, 1);
                    var verso = BookVerso;
                    verso.a = 1 - Mathf.SmoothStep(0, 1, (t - .54f) / .46f);
                    previous.Paper.color = verso;
                }
                rect.localRotation = Quaternion.Euler(0, 0, direction * curl * 2.5f);
                float shadow = .12f + .20f * curl;
                view.Current.Shadow.color = new Color(.13f, .22f, .20f, shadow);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!view.Deck || !view.Deck.gameObject.activeInHierarchy || !rect) yield break;
            previous.Paper.gameObject.SetActive(false);
            Destroy(previous.Paper.gameObject);
            view.Turning = null;
            view.Current.TextGroup.blocksRaycasts = view.Current.TextGroup.interactable = true;
            view.Current.Shadow.color = new Color(.13f, .22f, .20f, .12f);
            FinishBookTurn(view);
        }

        private void FinishBookTurn(BookView view)
        {
            LayoutBook(view, view.Deck.rectTransform.rect.width);
            RefreshBookPager(view);
            ScrollBook(view, 1);
            RememberBookPosition(view);
        }

        private static void ScrollBook(BookView view, float position)
        {
            if (!view.Scroll) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(view.Scroll.content);
            view.Scroll.Rebuild(CanvasUpdate.PostLayout);
            view.Scroll.StopMovement();
            view.Scroll.verticalNormalizedPosition = position;
        }

        private static void RevealBookFeedback(BookView view, RectTransform target)
        {
            var scroll = view.Scroll;
            if (!scroll) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.Rebuild(CanvasUpdate.PostLayout);
            float hiddenHeight = scroll.content.rect.height - scroll.viewport.rect.height;
            if (hiddenHeight <= 0) return;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, target);
            float deficit = scroll.viewport.rect.yMin + 8 - bounds.min.y;
            if (deficit > 0)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - deficit / hiddenHeight);
            }
        }

        private static void RefreshBookPager(BookView view)
        {
            Put(view.Number, (view.Index + 1) + " / " + view.Pages.Length);
            bool idle = view.Turning == null;
            bool reading = !view.Contents.gameObject.activeSelf;
            view.Previous.interactable = idle && reading && view.Index > 0;
            view.Next.interactable = idle && reading && view.Index + 1 < view.Pages.Length;
            view.IndexButton.interactable = idle;
            Put(ButtonText(view.IndexButton), reading ? "Obsah" : "Čítať");
            view.StudyActions.gameObject.SetActive(idle && reading && view.Index + 1 == view.Pages.Length);
            var events = EventSystem.current;
            if (!idle || !events) return;
            var selected = events.currentSelectedGameObject;
            if (selected == view.Next.gameObject && !view.Next.interactable)
                (view.Previous.interactable ? view.Previous : view.IndexButton).Select();
            else if (selected == view.Previous.gameObject && !view.Previous.interactable)
                (view.Next.interactable ? view.Next : view.IndexButton).Select();
        }

        private static void LayoutBook(BookView view, float width)
        {
            if (width <= 1) return;
            bool wide = width >= 700;
            view.PaperStart = wide ? .27f : 0;
            view.Cover.gameObject.SetActive(wide);
            InsetBookLayer(view.Cover, 0, view.PaperStart, new Vector2(8, 12), new Vector2(-3, -12));
            InsetBookLayer(view.StackEdge, view.PaperStart, 1, new Vector2(12, 5), new Vector2(-10, -11));
            InsetBookLayer(view.Spine, view.PaperStart, view.PaperStart, new Vector2(3, 9), new Vector2(12, -8));
            PlaceBookLeaf(view, view.Current);
            float preferred = MeasureBookLeaf(view.Current);
            if (view.Turning != null)
            {
                PlaceBookLeaf(view, view.Turning);
                preferred = Mathf.Max(preferred, MeasureBookLeaf(view.Turning));
            }
            SetHeight(view.Deck.rectTransform, Mathf.Max(wide ? 395 : 320, preferred + 32));
        }

        private static float MeasureBookLeaf(BookLeaf leaf)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(leaf.Content);
            return LayoutUtility.GetPreferredHeight(leaf.Content);
        }

        private static void PlaceBookLeaf(BookView view, BookLeaf leaf)
        {
            InsetBookLayer(leaf.Paper.rectTransform, view.PaperStart, 1, new Vector2(12, 11), new Vector2(-15, -9));
            var group = leaf.Content.GetComponent<VerticalLayoutGroup>();
            int horizontal = view.PaperStart > 0 ? 25 : 17;
            if (group.padding.left != horizontal)
                group.padding = new RectOffset(horizontal, horizontal, 19, 19);
        }

        private UnityEngine.UI.Image BookLayer(string name, Transform parent, Color color)
        {
            var image = ImageNode(name, parent, color);
            image.raycastTarget = false;
            return image;
        }

        private void DrawBookFrame(RectTransform parent, float inset, Color color)
        {
            var top = BookLayer("Top gilding", parent, color).rectTransform;
            Stretch(top, Vector2.up, Vector2.one);
            top.offsetMin = new Vector2(inset, -inset - 1);
            top.offsetMax = new Vector2(-inset, -inset);
            var bottom = BookLayer("Bottom gilding", parent, color).rectTransform;
            Stretch(bottom, Vector2.zero, Vector2.right);
            bottom.offsetMin = new Vector2(inset, inset);
            bottom.offsetMax = new Vector2(-inset, inset + 1);
            var left = BookLayer("Left gilding", parent, color).rectTransform;
            Stretch(left, Vector2.zero, Vector2.up);
            left.offsetMin = new Vector2(inset, inset);
            left.offsetMax = new Vector2(inset + 1, -inset);
            var right = BookLayer("Right gilding", parent, color).rectTransform;
            Stretch(right, Vector2.right, Vector2.one);
            right.offsetMin = new Vector2(-inset - 1, inset);
            right.offsetMax = new Vector2(-inset, -inset);
        }

        private static void InsetBookLayer(RectTransform rect, float left, float right, Vector2 lower, Vector2 upper)
        {
            Stretch(rect, new Vector2(left, 0), new Vector2(right, 1));
            rect.offsetMin = lower;
            rect.offsetMax = upper;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class LumenBookCompass : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            Vector2 center = bounds.center;
            float radius = Mathf.Min(bounds.width, bounds.height) * .43f;
            if (radius < 2) return;

            const int slices = 40;
            for (int i = 0; i < slices; i++)
            {
                float a = i * Mathf.PI * 2 / slices, b = (i + 1) * Mathf.PI * 2 / slices;
                Vector2 start = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 end = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                AddQuad(mesh, center + start * radius, center + start * (radius - 1),
                    center + end * (radius - 1), center + end * radius);
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * .5f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 cross = new Vector2(-direction.y, direction.x);
                float tip = radius * (i % 2 == 0 ? .72f : 1.17f);
                AddQuad(mesh, center, center + cross * 5, center + direction * tip, center - cross * 5);
            }
            AddQuad(mesh, center + Vector2.up * 6, center + Vector2.right * 6,
                center + Vector2.down * 6, center + Vector2.left * 6);
        }

        private void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }

    internal sealed class LumenBookGestures : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private LumenScrollRect scroll;
        private Canvas canvas;
        private Action<int> turn;
        private Action<float> resize;
        private float measuredWidth = -1;
        private int dragPointer = int.MinValue;
        private bool turningGesture;
        private PointerEventData scrollDrag;

        public void Configure(LumenScrollRect host, Canvas surface, Action<int> turnPage, Action<float> onResize)
        {
            scroll = host;
            canvas = surface;
            turn = turnPage;
            resize = onResize;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            // Arrows belong to EventSystem focus navigation. Paging gets its own keys.
            if ((keys != null && keys.pageUpKey.wasPressedThisFrame)
                || (pad != null && pad.leftShoulder.wasPressedThisFrame)) turn?.Invoke(-1);
            else if ((keys != null && keys.pageDownKey.wasPressedThisFrame)
                || (pad != null && pad.rightShoulder.wasPressedThisFrame)) turn?.Invoke(1);
        }

        private void OnDisable()
        {
            if (scrollDrag != null) scroll?.OnEndDrag(scrollDrag);
            dragPointer = int.MinValue;
            turningGesture = false;
            scrollDrag = null;
        }

        private void LateUpdate()
        {
            float width = ((RectTransform)transform).rect.width;
            if (width <= 1 || Mathf.Abs(width - measuredWidth) < .5f) return;
            measuredWidth = width;
            resize?.Invoke(width);
        }

        public void OnInitializePotentialDrag(PointerEventData data)
        {
            if (dragPointer == int.MinValue) scroll?.OnInitializePotentialDrag(data);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || dragPointer != int.MinValue) return;
            dragPointer = data.pointerId;
            Vector2 delta = data.position - data.pressPosition;
            turningGesture = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 1.35f;
            if (!turningGesture)
            {
                scrollDrag = data;
                scroll?.OnBeginDrag(data);
            }
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId == dragPointer && !turningGesture) scroll?.OnDrag(data);
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (data.pointerId != dragPointer) return;
            dragPointer = int.MinValue;
            if (!turningGesture)
            {
                scroll?.OnEndDrag(data);
                scrollDrag = null;
                return;
            }
            Vector2 delta = data.position - data.pressPosition;
            float pixels = 56 * (canvas ? canvas.scaleFactor : 1);
            if (Mathf.Abs(delta.x) >= pixels && Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 1.35f)
                turn?.Invoke(delta.x < 0 ? 1 : -1);
        }
    }
}
