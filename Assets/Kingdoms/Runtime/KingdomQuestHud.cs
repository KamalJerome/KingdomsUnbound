using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        const int QuestListHeight = 334, QuestListWidth = 276, QuestRowHeight = 53;
        static readonly Color QuestGreen = new(.57f, .84f, .42f);
        static readonly (string title, string summary, string first, string second, int xp)[] TutorialEntries =
        {
            ("Establish Supplies", "Set up steady sources of timber and stone for your kingdom.", "lumberyard", "quarry", 100),
            ("Diversify Production", "Add wheat and iron ore to your kingdom's supply.", "farm", "mine", 150)
        };

        sealed class QuestRow
        {
            public Button Button;
            public RectTransform Accent;
            public TextMeshProUGUI Status;
        }

        sealed class QuestGoal
        {
            public RectTransform Row, Check, Progress;
            public TextMeshProUGUI Title, Count;
        }

        readonly QuestRow[] tutorialRows = new QuestRow[TutorialEntries.Length];
        readonly QuestRow[] choiceRows = new QuestRow[Settlement.QuestOptions.Count];
        readonly QuestGoal[] questGoals = new QuestGoal[2];
        RectTransform questPanel, questList;
        ScrollRect questScroll;
        TextMeshProUGUI questLevel, questNextLevel, questListTitle, questTitle, questStatus, questDescription, questReward, questFeedback;
        RectTransform questXpFill;
        RawImage questArt;
        Button questAction;
        TextMeshProUGUI questActionText;
        int viewedTutorial = -1, lastTutorialStep = -1;
        QuestKind viewedQuest;

        void BuildQuestJournal(RectTransform root)
        {
            questPanel = CenteredMenu(root, "Quest Journal", "Quest Journal", out _);
            questLevel = Label(questPanel, "", 19, 18, 53, 246, 27, Cream, true, true);
            questNextLevel = Label(questPanel, "", 16, 357, 53, 445, 27, Muted, singleLine: true);
            questNextLevel.alignment = TextAlignmentOptions.Right;
            questXpFill = ProgressBar(questPanel, 18, 89, CenteredMenuWidth - 36, 6);
            questXpFill.parent.GetComponent<Image>().color = Card;

            var listPanel = Rect(questPanel, "Quest List", TopLeft, new(18, -110), new(301, 376));
            Fill(listPanel, Dark, false);
            questListTitle = Label(listPanel, "", 17, 10, 0, 279, 37, Gold, true, true);
            var viewport = Rect(listPanel, "Quest List Viewport", TopLeft, new(6, -36), new(QuestListWidth, QuestListHeight));
            Fill(viewport, Color.clear, true);
            viewport.gameObject.AddComponent<RectMask2D>();
            questList = Rect(viewport, "Quest List Content", TopLeft, Vector2.zero, new(QuestListWidth, 0));
            questScroll = listPanel.gameObject.AddComponent<ScrollRect>();
            questScroll.viewport = viewport;
            questScroll.content = questList;
            questScroll.horizontal = false;
            questScroll.movementType = ScrollRect.MovementType.Clamped;
            questScroll.inertia = false;
            questScroll.scrollSensitivity = QuestRowHeight;
            var track = Rect(listPanel, "Quest List Scrollbar", TopLeft, new(287, -36), new(8, QuestListHeight));
            Fill(track, Ink, true);
            var handle = Rect(track, "Scroll Thumb", UiCenter, Vector2.zero, Vector2.zero);
            var scrollBar = track.gameObject.AddComponent<Scrollbar>();
            scrollBar.targetGraphic = Fill(handle, Gold, true);
            scrollBar.handleRect = handle;
            scrollBar.direction = Scrollbar.Direction.BottomToTop;
            questScroll.verticalScrollbar = scrollBar;
            questScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            for (int i = 0; i < tutorialRows.Length; i++)
            {
                int step = i;
                tutorialRows[i] = BuildQuestRow(TutorialEntries[i].title, () =>
                {
                    viewedTutorial = step;
                    viewedQuest = QuestKind.None;
                    RefreshQuestJournal(game.State);
                });
            }
            for (int i = 0; i < choiceRows.Length; i++)
            {
                var option = Settlement.QuestOptions[i];
                choiceRows[i] = BuildQuestRow(option.Title, () =>
                {
                    viewedTutorial = -1;
                    viewedQuest = option.Kind;
                    RefreshQuestJournal(game.State);
                });
            }

            var detail = Rect(questPanel, "Quest Detail", TopLeft, new(331, -110), new(471, 376));
            Fill(detail, Dark, false);
            questStatus = Label(detail, "", 15, 16, 8, 298, 25, Gold, singleLine: true);
            questTitle = Label(detail, "", 26, 16, 32, 300, 42, Cream, true, true);
            questDescription = Label(detail, "", 17, 16, 76, 291, 50, Muted);
            questDescription.alignment = TextAlignmentOptions.TopLeft;
            questArt = ImageAt(detail, "Quest Illustration", 324, 7, 126, 116);
            Fill(Rect(detail, "Objectives Divider", TopLeft, new(16, -135), new(439, 1)), Card, false);
            Label(detail, "Objectives", 17, 16, 143, 439, 25, Gold, true, true);
            for (int i = 0; i < questGoals.Length; i++) questGoals[i] = BuildQuestGoal(detail, 172 + i * 45);

            Fill(Rect(detail, "Reward Divider", TopLeft, new(16, -270), new(439, 1)), Card, false);
            questReward = Label(detail, "", 19, 16, 280, 219, 27, Gold, true, true);
            questFeedback = Label(detail, "", 15, 16, 321, 439, 40, Muted);
            questFeedback.alignment = TextAlignmentOptions.TopLeft;
            questAction = Button(detail, "", 262, 276, 193, 36, QuestAction, true);
            questActionText = questAction.GetComponentInChildren<TextMeshProUGUI>();
            questPanel.gameObject.SetActive(false);
        }

        QuestRow BuildQuestRow(string title, Action select)
        {
            var button = Button(questList, null, 0, 0, QuestListWidth, 47, select);
            button.name = title;
            var row = (RectTransform)button.transform;
            var accent = Rect(row, "Selected Quest Accent", TopLeft, Vector2.zero, new(3, 47));
            Fill(accent, Gold, false);
            Label(row, title, 18, 12, 2, 251, 23, Cream, true, true);
            return new QuestRow { Button = button, Accent = accent, Status = Label(row, "", 14, 12, 25, 251, 19, Muted, singleLine: true) };
        }

        QuestGoal BuildQuestGoal(RectTransform parent, int y)
        {
            var row = Rect(parent, "Quest Objective", TopLeft, new(16, -y), new(439, 42));
            Fill(row, Card, false);
            var box = Rect(row, "Checkbox", TopLeft, new(10, -10), new(18, 18));
            Fill(box, Gold, false);
            Fill(Rect(box, "Checkbox Interior", TopLeft, new(1, -1), new(16, 16)), Ink, false);
            var check = Rect(box, "Green Check", UiCenter, Vector2.zero, new(16, 16));
            var shortStroke = Rect(check, "Short Stroke", UiCenter, new(-3.5f, -1.5f), new(6, 2.5f));
            var longStroke = Rect(check, "Long Stroke", UiCenter, new(2, 0), new(11, 2.5f));
            shortStroke.localRotation = Quaternion.Euler(0, 0, -45);
            longStroke.localRotation = Quaternion.Euler(0, 0, 48);
            Fill(shortStroke, QuestGreen, false);
            Fill(longStroke, QuestGreen, false);
            var count = Label(row, "", 15, 353, 4, 77, 29, Muted, singleLine: true);
            count.alignment = TextAlignmentOptions.Right;
            return new QuestGoal
            {
                Row = row, Check = check, Progress = ProgressBar(row, 37, 33, 392, 5), Count = count,
                Title = Label(row, "", 17, 37, 4, 312, 29, Cream, singleLine: true)
            };
        }

        void RefreshQuestJournal(Settlement state)
        {
            int level = state.PlayerLevel;
            long currentThreshold = Settlement.XpForLevel(level), nextThreshold = Settlement.XpForLevel(level + 1);
            bool capped = level == state.PlayerLevelCeiling && state.CastleLevel < state.Castle.Definition.MaxLevel;
            questLevel.text = $"Level {level}  ·  {state.PlayerXp:N0} XP";
            questNextLevel.text = capped ? $"XP banked until Castle level {state.CastleLevel + 1}" :
                $"{Math.Max(0, nextThreshold - state.PlayerXp):N0} XP to level {level + 1}";
            SetProgress(questXpFill, capped ? 1 : Mathf.Clamp01((float)(state.PlayerXp - currentThreshold) /
                Math.Max(1, nextThreshold - currentThreshold)));

            bool tutorial = state.TutorialStep < TutorialEntries.Length;
            bool chapterChanged = lastTutorialStep != state.TutorialStep;
            if (chapterChanged)
            {
                lastTutorialStep = state.TutorialStep;
                viewedTutorial = tutorial ? state.TutorialStep : -1;
                viewedQuest = state.ActiveQuest;
            }
            questListTitle.text = tutorial ? "Tutorial" : "Kingdom Quests";

            int visible = 0;
            QuestKind first = QuestKind.None;
            for (int i = 0; i < choiceRows.Length; i++)
            {
                var option = Settlement.QuestOptions[i];
                bool offered = option.Kind == state.ActiveQuest || state.CanOfferQuest(option.Kind);
                choiceRows[i].Button.gameObject.SetActive(offered);
                if (!offered) continue;
                if (first == QuestKind.None) first = option.Kind;
            }
            if (!tutorial && viewedTutorial < 0 && viewedQuest != state.ActiveQuest && !state.CanOfferQuest(viewedQuest))
                viewedQuest = state.ActiveQuest == QuestKind.None ? first : state.ActiveQuest;
            if (!tutorial && viewedTutorial < 0 && viewedQuest == QuestKind.None)
                viewedQuest = first;

            for (int i = 0; i < choiceRows.Length; i++)
            {
                var row = choiceRows[i];
                if (!row.Button.gameObject.activeSelf) continue;
                var option = Settlement.QuestOptions[i];
                bool active = option.Kind == state.ActiveQuest;
                long reward = active ? state.ActiveQuestReward : state.QuestReward(option);
                string difficulty = option.Hard ? "Hard" : "Medium";
                SetQuestRow(row, visible++, viewedQuest == option.Kind,
                    active ? $"Active  ·  {difficulty}" : $"{difficulty}  ·  {reward:N0} XP", active ? Gold : Muted);
            }

            for (int i = 0; i < tutorialRows.Length; i++)
            {
                bool completed = state.TutorialStep > i;
                SetQuestRow(tutorialRows[i], visible++, viewedTutorial == i,
                    completed ? "Tutorial  ·  Completed" : state.TutorialStep == i ? "Tutorial  ·  Active" : "Tutorial  ·  Upcoming",
                    completed ? QuestGreen : Muted);
            }
            questList.sizeDelta = new Vector2(QuestListWidth, visible * QuestRowHeight - 6);
            if (chapterChanged) questScroll.verticalNormalizedPosition = 1;

            if (viewedTutorial >= 0) RefreshTutorialQuest(state, viewedTutorial);
            else RefreshKingdomQuest(state);
        }

        static void SetQuestRow(QuestRow row, int index, bool selected, string status, Color statusColor)
        {
            ((RectTransform)row.Button.transform).anchoredPosition = new Vector2(0, -index * QuestRowHeight);
            var colors = row.Button.colors;
            colors.normalColor = colors.selectedColor = selected ? Wine : Card;
            row.Button.colors = colors;
            row.Accent.gameObject.SetActive(selected);
            row.Status.text = status;
            row.Status.color = statusColor;
        }

        void RefreshTutorialQuest(Settlement state, int step)
        {
            var entry = TutorialEntries[step];
            bool completed = state.TutorialStep > step;
            bool active = state.TutorialStep == step;
            questStatus.text = completed ? "Completed tutorial" : active ? "Active tutorial" : "Upcoming tutorial";
            questTitle.text = entry.title;
            questDescription.text = entry.summary;
            questReward.text = $"Reward  ·  {entry.xp:N0} XP";
            questFeedback.text = active ? "Open Resources, choose a building, then click a green footprint. Press R to rotate." :
                completed ? "Reward earned" : "Complete Establish Supplies to start this quest.";
            questActionText.text = "Open Resources";
            questAction.gameObject.SetActive(active);
            ShowQuestArt(entry.first);
            SetQuestGoal(questGoals[0], $"Complete a {QuestBuilding(entry.first).title}", completed || state.HasCompleted(entry.first) ? 1 : 0, 1);
            string second = QuestBuilding(entry.second).title;
            SetQuestGoal(questGoals[1], $"Complete {(second == "Iron Mine" ? "an" : "a")} {second}",
                completed || state.HasCompleted(entry.second) ? 1 : 0, 1);
        }

        void RefreshKingdomQuest(Settlement state)
        {
            var option = Settlement.QuestOptions.First(item => item.Kind == viewedQuest);
            bool active = state.ActiveQuest == viewedQuest;
            bool switching = !active && state.ActiveQuest != QuestKind.None;
            questStatus.text = (option.Hard ? "Hard quest" : "Medium quest") + (active ? "  ·  Active" : "");
            questTitle.text = option.Title;
            questDescription.text = option.Objective + ".";
            questReward.text = $"Reward  ·  {(active ? state.ActiveQuestReward : state.QuestReward(option)):N0} XP";
            questFeedback.text = switching ? "Switching quests resets progress on your active quest." :
                state.LatestQuestReward ?? (active ? "Your progress updates as you play." : "");
            questActionText.text = switching ? "Switch Quest" : "Accept Quest";
            questAction.gameObject.SetActive(!active);
            var (primary, secondary, art) = option.Kind switch
            {
                QuestKind.Wood => ("Produce Wood", "", "lumberyard"),
                QuestKind.Stone => ("Produce Stone", "", "quarry"),
                QuestKind.ProducerUpgrades => ("Upgrade raw producers", "", "lumberyard"),
                QuestKind.Food => ("Produce Food", "", "bakery"),
                QuestKind.Iron => ("Produce Iron", "", "foundry"),
                QuestKind.Storehouse => ("Complete a Storehouse", "", "storehouse"),
                QuestKind.Supplies => ("Produce Wood", "Produce Stone", "lumberyard"),
                QuestKind.Processing => ("Produce Food", "Produce Iron", "foundry"),
                QuestKind.Expansion => ("Complete a wall expansion", "Upgrade buildings", "wall"),
                _ => (option.Objective, "", "")
            };
            ShowQuestArt(art);
            SetQuestGoal(questGoals[0], primary, active ? state.QuestProgress : 0, option.Target);
            SetQuestGoal(questGoals[1], secondary, active ? state.QuestSecondaryProgress : 0, option.SecondaryTarget);
        }

        static void SetQuestGoal(QuestGoal goal, string title, int progress, int target)
        {
            goal.Row.gameObject.SetActive(target > 0);
            if (target <= 0) return;
            bool completed = progress >= target;
            goal.Title.text = title;
            goal.Count.text = target > 1 ? $"{progress:N0} / {target:N0}" : "";
            goal.Count.color = completed ? QuestGreen : Muted;
            goal.Check.gameObject.SetActive(completed);
            goal.Progress.parent.gameObject.SetActive(target > 1);
            SetProgress(goal.Progress, (float)progress / target);
        }

        BuildingDefinition QuestBuilding(string id) => Array.Find(game.Catalog.buildings, definition => definition.id == id);

        void ShowQuestArt(string id)
        {
            var preview = QuestBuilding(id)?.heroPreviews.FirstOrDefault();
            ShowArt(questArt, preview ? preview : game.Catalog.researchEmblem, 126, 116);
        }

        void QuestAction()
        {
            if (viewedTutorial < 0) game.AcceptQuest(viewedQuest);
            else
            {
                category = 0;
                ToggleCatalog();
            }
        }
    }
}
