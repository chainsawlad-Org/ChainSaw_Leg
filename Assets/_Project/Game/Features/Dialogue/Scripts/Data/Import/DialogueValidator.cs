
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueValidator
    {
        public bool Validate(DialogueJsonData data)
        {
            if (data == null)
            {
                Debug.LogError("Dialogue JSON data is null.");
                return false;
            }

            if (data.Dialogues == null)
            {
                Debug.LogError(
                    "Dialogue JSON does not contain 'Dialogues'.");
                return false;
            }

            if (data.Nodes == null)
            {
                Debug.LogError(
                    "Dialogue JSON does not contain 'Nodes'.");
                return false;
            }

            if (data.Choices == null)
            {
                Debug.LogError(
                    "Dialogue JSON does not contain 'Choices'.");
                return false;
            }

            if (data.Outcomes == null)
            {
                Debug.LogError(
                    "Dialogue JSON does not contain 'Outcomes'.");
                return false;
            }

            if (!ValidateDialogues(data))
                return false;

            if (!ValidateNodes(data))
                return false;

            if (!ValidateChoices(data))
                return false;

            if (!ValidateOutcomes(data))
                return false;

            return true;
        }

        private bool ValidateDialogues(DialogueJsonData data)
        {
            HashSet<string> dialogueIds = new(
                StringComparer.Ordinal);

            foreach (DialogueJsonEntry dialogue in data.Dialogues)
            {
                if (dialogue == null)
                {
                    Debug.LogError(
                        "Dialogue JSON contains a null dialogue entry.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(dialogue.dialogue_id))
                {
                    Debug.LogError(
                        "Dialogue has empty 'dialogue_id'.");
                    return false;
                }

                if (!dialogueIds.Add(dialogue.dialogue_id))
                {
                    Debug.LogError(
                        $"Duplicate dialogue ID: '{dialogue.dialogue_id}'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(dialogue.title))
                {
                    Debug.LogError(
                        $"Dialogue '{dialogue.dialogue_id}' has empty 'title'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(dialogue.start_node_id))
                {
                    Debug.LogError(
                        $"Dialogue '{dialogue.dialogue_id}' has empty 'start_node_id'.");
                    return false;
                }
            }

            return true;
        }

        private bool ValidateNodes(DialogueJsonData data)
        {
            HashSet<string> dialogueIds = new(
                StringComparer.Ordinal);

            foreach (DialogueJsonEntry dialogue in data.Dialogues)
                dialogueIds.Add(dialogue.dialogue_id);

            HashSet<string> nodeKeys = new(
                StringComparer.Ordinal);

            Dictionary<string, DialogueNodeType> nodeTypes = new(
                StringComparer.Ordinal);

            foreach (DialogueNodeJsonEntry node in data.Nodes)
            {
                if (node == null)
                {
                    Debug.LogError(
                        "Dialogue JSON contains a null node entry.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(node.node_id))
                {
                    Debug.LogError("Node has empty 'node_id'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(node.dialogue_id))
                {
                    Debug.LogError(
                        $"Node '{node.node_id}' has empty 'dialogue_id'.");
                    return false;
                }

                if (!dialogueIds.Contains(node.dialogue_id))
                {
                    Debug.LogError(
                        $"Node '{node.node_id}' references non-existent " +
                        $"dialogue '{node.dialogue_id}'.");
                    return false;
                }

                string nodeKey = CreateNodeKey(
                    node.dialogue_id,
                    node.node_id);

                if (!nodeKeys.Add(nodeKey))
                {
                    Debug.LogError(
                        $"Duplicate node ID '{node.node_id}' " +
                        $"inside dialogue '{node.dialogue_id}'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(node.type) ||
                    !Enum.TryParse(
                        node.type,
                        true,
                        out DialogueNodeType nodeType))
                {
                    Debug.LogError(
                        $"Node '{node.node_id}' in dialogue " +
                        $"'{node.dialogue_id}' has invalid type '{node.type}'.");
                    return false;
                }

                nodeTypes.Add(nodeKey, nodeType);

                if (string.IsNullOrWhiteSpace(node.speaker))
                {
                    Debug.LogError(
                        $"Node '{node.node_id}' has empty 'speaker'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(node.text_key))
                {
                    Debug.LogError(
                        $"Node '{node.node_id}' has empty 'text_key'.");
                    return false;
                }

                if (nodeType == DialogueNodeType.Choice &&
                    !string.IsNullOrWhiteSpace(node.next_node_id))
                {
                    Debug.LogError(
                        $"Choice node '{node.node_id}' must have empty " +
                        "'next_node_id'. Its transitions belong to Choices.");
                    return false;
                }
            }

            // Validate node transitions.
            foreach (DialogueNodeJsonEntry node in data.Nodes)
            {
                if (string.IsNullOrWhiteSpace(node.next_node_id))
                    continue;

                string targetKey = CreateNodeKey(
                    node.dialogue_id,
                    node.next_node_id);

                if (!nodeKeys.Contains(targetKey))
                {
                    Debug.LogError(
                        $"Node '{node.node_id}' in dialogue " +
                        $"'{node.dialogue_id}' references non-existent " +
                        $"next node '{node.next_node_id}'.");
                    return false;
                }
            }

            // Validate dialogue start nodes.
            foreach (DialogueJsonEntry dialogue in data.Dialogues)
            {
                string startNodeKey = CreateNodeKey(
                    dialogue.dialogue_id,
                    dialogue.start_node_id);

                if (!nodeKeys.Contains(startNodeKey))
                {
                    Debug.LogError(
                        $"Dialogue '{dialogue.dialogue_id}' references " +
                        $"non-existent start node '{dialogue.start_node_id}'.");
                    return false;
                }
            }

            return true;
        }

        private bool ValidateChoices(DialogueJsonData data)
        {
            HashSet<string> nodeKeys = new(
                StringComparer.Ordinal);

            Dictionary<string, DialogueNodeType> nodeTypes = new(
                StringComparer.Ordinal);

            foreach (DialogueNodeJsonEntry node in data.Nodes)
            {
                string nodeKey = CreateNodeKey(
                    node.dialogue_id,
                    node.node_id);

                nodeKeys.Add(nodeKey);

                nodeTypes.Add(
                    nodeKey,
                    Enum.Parse<DialogueNodeType>(node.type, true));
            }

            HashSet<string> choiceIds = new(
                StringComparer.Ordinal);

            Dictionary<string, int> choicesPerNode = new(
                StringComparer.Ordinal);

            foreach (DialogueChoiceJsonEntry choice in data.Choices)
            {
                if (choice == null)
                {
                    Debug.LogError(
                        "Dialogue JSON contains a null choice entry.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(choice.choice_id))
                {
                    Debug.LogError("Choice has empty 'choice_id'.");
                    return false;
                }

                if (!choiceIds.Add(choice.choice_id))
                {
                    Debug.LogError(
                        $"Duplicate choice ID: '{choice.choice_id}'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(choice.dialogue_id))
                {
                    Debug.LogError(
                        $"Choice '{choice.choice_id}' has empty 'dialogue_id'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(choice.node_id))
                {
                    Debug.LogError(
                        $"Choice '{choice.choice_id}' has empty 'node_id'.");
                    return false;
                }

                string ownerNodeKey = CreateNodeKey(
                    choice.dialogue_id,
                    choice.node_id);

                if (!nodeKeys.Contains(ownerNodeKey))
                {
                    Debug.LogError(
                        $"Choice '{choice.choice_id}' references " +
                        $"non-existent node '{choice.node_id}' " +
                        $"in dialogue '{choice.dialogue_id}'.");
                    return false;
                }

                if (nodeTypes[ownerNodeKey] != DialogueNodeType.Choice)
                {
                    Debug.LogError(
                        $"Choice '{choice.choice_id}' belongs to node " +
                        $"'{choice.node_id}', but this node is not a Choice node.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(choice.text_key))
                {
                    Debug.LogError(
                        $"Choice '{choice.choice_id}' has empty 'text_key'.");
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(choice.next_node_id))
                {
                    string targetNodeKey = CreateNodeKey(
                        choice.dialogue_id,
                        choice.next_node_id);

                    if (!nodeKeys.Contains(targetNodeKey))
                    {
                        Debug.LogError(
                            $"Choice '{choice.choice_id}' in dialogue " +
                            $"'{choice.dialogue_id}' references non-existent " +
                            $"next node '{choice.next_node_id}'.");
                        return false;
                    }
                }

                if (!choicesPerNode.ContainsKey(ownerNodeKey))
                    choicesPerNode.Add(ownerNodeKey, 0);

                choicesPerNode[ownerNodeKey]++;
            }

            // Every Choice node must have at least one choice.
            // Line nodes must not have choices.
            foreach (KeyValuePair<string, DialogueNodeType> pair in nodeTypes)
            {
                bool hasChoices = choicesPerNode.TryGetValue(
                    pair.Key,
                    out int choiceCount);

                if (pair.Value == DialogueNodeType.Choice && !hasChoices)
                {
                    Debug.LogError(
                        $"Choice node '{pair.Key}' has no choices.");
                    return false;
                }

                if (pair.Value == DialogueNodeType.Line && hasChoices)
                {
                    Debug.LogError(
                        $"Line node '{pair.Key}' must not have choices.");
                    return false;
                }
            }

            return true;
        }

        private bool ValidateOutcomes(DialogueJsonData data)
        {
            HashSet<string> outcomeIds = new(
                StringComparer.Ordinal);

            foreach (DialogueOutcomeJsonEntry outcome in data.Outcomes)
            {
                if (outcome == null)
                {
                    Debug.LogError(
                        "Dialogue JSON contains a null outcome entry.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(outcome.outcome_id))
                {
                    Debug.LogError(
                        "Outcome has empty 'outcome_id'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(outcome.action_type))
                {
                    Debug.LogError(
                        $"Outcome '{outcome.outcome_id}' has empty 'action_type'.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(outcome.target_id))
                {
                    Debug.LogError(
                        $"Outcome '{outcome.outcome_id}' has empty 'target_id'.");
                    return false;
                }

                // Several action rows may share the same outcome_id.
                outcomeIds.Add(outcome.outcome_id);
            }

            foreach (DialogueChoiceJsonEntry choice in data.Choices)
            {
                if (string.IsNullOrWhiteSpace(choice.outcome_id))
                    continue;

                if (!outcomeIds.Contains(choice.outcome_id))
                {
                    Debug.LogError(
                        $"Choice '{choice.choice_id}' references " +
                        $"non-existent outcome '{choice.outcome_id}'.");
                    return false;
                }
            }

            return true;
        }

        private static string CreateNodeKey(
            string dialogueId,
            string nodeId)
        {
            return $"{dialogueId}:{nodeId}";
        }
    }
}
