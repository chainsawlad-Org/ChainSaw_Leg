using System;
using System.Collections.Generic;
using System.IO;
using ChainSawLeg.Game.Shared;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueDatabaseService
        : ApplicationServiceBase, IDialogueDatabase
    {
        private const string RelativeJsonPath =
            "_Project/Game/Features/Dialogue/Scripts/Data/Replicas/University.json";

        private readonly DialogueImporter importer;

        private Dictionary<string, Dialogue> dialoguesById =
            new Dictionary<string, Dialogue>(StringComparer.Ordinal);

        private Dictionary<string, DialogueOutcome> outcomesById =
            new Dictionary<string, DialogueOutcome>(StringComparer.Ordinal);

        public bool IsBuilt { get; private set; }

        public DialogueDatabaseService(DialogueImporter importer)
        {
            this.importer = importer;
        }

        public override UniTask Initialize()
        {

            IsBuilt = false;

            dialoguesById.Clear();
            outcomesById.Clear();

            string jsonPath = Path.Combine(
                Application.dataPath,
                RelativeJsonPath);

            if (!File.Exists(jsonPath))
            {
                IsBuilt = false;

                Debug.LogError(
                    $"[DialogueDatabase] JSON file not found: {jsonPath}");

                return UniTask.CompletedTask;
            }

            DialogueBuildResult result = importer.Import(jsonPath);

            if (result == null)
            {
                IsBuilt = false;

                Debug.LogError(
                    "[DialogueDatabase] Failed to import dialogue data.");

                return UniTask.CompletedTask;
            }

            Dictionary<string, Dialogue> newDialogues =
                BuildDialogueDatabase(result.Dialogues);

            if (newDialogues == null)
            {
                IsBuilt = false;
                return UniTask.CompletedTask;
            }

            Dictionary<string, DialogueOutcome> newOutcomes =
                BuildOutcomeDatabase(result.Outcomes);

            if (newOutcomes == null)
            {
                IsBuilt = false;
                return UniTask.CompletedTask;
            }

            dialoguesById = newDialogues;
            outcomesById = newOutcomes;

            IsBuilt = true;

            Debug.Log(
                $"[DialogueDatabase] Successfully built. " +
                $"Loaded dialogues: {dialoguesById.Count}, " +
                $"Outcomes: {outcomesById.Count}");

            return UniTask.CompletedTask;
        }

        private Dictionary<string, Dialogue> BuildDialogueDatabase(
            IReadOnlyList<Dialogue> dialogues)
        {
            Dictionary<string, Dialogue> result =
                new Dictionary<string, Dialogue>(StringComparer.Ordinal);

            foreach (Dialogue dialogue in dialogues)
            {
                if (dialogue == null)
                {
                    Debug.LogError(
                        "[DialogueDatabase] Imported dialogue is null.");

                    return null;
                }

                if (string.IsNullOrWhiteSpace(dialogue.Id))
                {
                    Debug.LogError(
                        "[DialogueDatabase] Dialogue has an empty ID.");

                    return null;
                }

                if (result.ContainsKey(dialogue.Id))
                {
                    Debug.LogError(
                        $"[DialogueDatabase] Duplicate dialogue ID: {dialogue.Id}");

                    return null;
                }

                result.Add(dialogue.Id, dialogue);
            }

            return result;
        }

        private Dictionary<string, DialogueOutcome> BuildOutcomeDatabase(
            IReadOnlyDictionary<string, DialogueOutcome> outcomes)
        {
            Dictionary<string, DialogueOutcome> result =
                new Dictionary<string, DialogueOutcome>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, DialogueOutcome> pair in outcomes)
            {
                DialogueOutcome outcome = pair.Value;

                if (outcome == null)
                {
                    Debug.LogError(
                        "[DialogueDatabase] Imported outcome is null.");

                    return null;
                }

                if (string.IsNullOrWhiteSpace(outcome.Id))
                {
                    Debug.LogError(
                        "[DialogueDatabase] Outcome has an empty ID.");

                    return null;
                }

                if (result.ContainsKey(outcome.Id))
                {
                    Debug.LogError(
                        $"[DialogueDatabase] Duplicate outcome ID: {outcome.Id}");

                    return null;
                }

                if (pair.Key != outcome.Id)
                {
                    Debug.LogError(
                        $"[DialogueDatabase] Outcome dictionary key '{pair.Key}' " +
                        $"does not match outcome ID '{outcome.Id}'.");

                    return null;
                }

                result.Add(outcome.Id, outcome);
            }

            return result;
        }

        public Dialogue GetDialogue(string dialogueId)
        {
            if (TryGetDialogue(dialogueId, out Dialogue dialogue))
                return dialogue;

            throw new KeyNotFoundException(
                $"[DialogueDatabase] Dialogue not found: '{dialogueId}'.");
        }

        public bool TryGetDialogue(
            string dialogueId,
            out Dialogue dialogue)
        {
            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                dialogue = null;
                return false;
            }

            return dialoguesById.TryGetValue(dialogueId, out dialogue);
        }

        public bool Contains(string dialogueId)
        {
            return !string.IsNullOrWhiteSpace(dialogueId)
                && dialoguesById.ContainsKey(dialogueId);
        }

        public IReadOnlyCollection<Dialogue> GetAll()
        {
            return dialoguesById.Values;
        }

        public DialogueOutcome GetOutcome(string outcomeId)
        {
            if (TryGetOutcome(outcomeId, out DialogueOutcome outcome))
                return outcome;

            throw new KeyNotFoundException(
                $"[DialogueDatabase] Outcome not found: '{outcomeId}'.");
        }

        public bool TryGetOutcome(
            string outcomeId,
            out DialogueOutcome outcome)
        {
            if (string.IsNullOrWhiteSpace(outcomeId))
            {
                outcome = null;
                return false;
            }

            return outcomesById.TryGetValue(outcomeId, out outcome);
        }

        public bool ContainsOutcome(string outcomeId)
        {
            return !string.IsNullOrWhiteSpace(outcomeId)
                && outcomesById.ContainsKey(outcomeId);
        }

        public IReadOnlyCollection<DialogueOutcome> GetAllOutcomes()
        {
            return outcomesById.Values;
        }

        public override UniTask Dispose()
        {
            dialoguesById.Clear();
            outcomesById.Clear();

            IsBuilt = false;

            return UniTask.CompletedTask;
        }
    }
}