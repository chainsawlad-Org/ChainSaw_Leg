using System;
using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueBuilder
    {
        public DialogueBuildResult Build(DialogueJsonData data)
        {
            Dictionary<string, DialogueOutcome> outcomes =
                BuildOutcomes(data);

            Dictionary<string, List<DialogueChoice>> choicesByNode =
                BuildChoices(data);

            Dictionary<string, List<DialogueNodeJsonEntry>> nodesByDialogue =
                GroupNodesByDialogue(data);

            List<Dialogue> dialogues =
                new(data.Dialogues.Count);

            foreach (DialogueJsonEntry dialogueData in data.Dialogues)
            {
                Dictionary<string, DialogueNode> nodes = new();

                if (nodesByDialogue.TryGetValue(
                        dialogueData.dialogue_id,
                        out List<DialogueNodeJsonEntry> dialogueNodes))
                {
                    foreach (DialogueNodeJsonEntry nodeData in dialogueNodes)
                    {
                        string nodeKey = CreateNodeKey(
                            nodeData.dialogue_id,
                            nodeData.node_id);

                        List<DialogueChoice> choices = new();

                        if (choicesByNode.TryGetValue(
                                nodeKey,
                                out List<DialogueChoice> nodeChoices))
                        {
                            choices = nodeChoices;
                        }

                        DialogueNode node = new DialogueNode(
                            nodeData.node_id,
                            Enum.Parse<DialogueNodeType>(nodeData.type, true),
                            nodeData.speaker,
                            nodeData.text_key,
                            nodeData.next_node_id,
                            choices);

                        nodes.Add(node.Id, node);
                    }
                }

                Dialogue dialogue = new Dialogue(
                    dialogueData.dialogue_id,
                    dialogueData.title,
                    dialogueData.start_node_id,
                    nodes);

                dialogues.Add(dialogue);
            }

            return new DialogueBuildResult(dialogues, outcomes);
        }

        private Dictionary<string, DialogueOutcome> BuildOutcomes(DialogueJsonData data)
        {
            Dictionary<string, List<DialogueOutcomeAction>> actionsByOutcome = new();

            foreach (DialogueOutcomeJsonEntry outcomeData in data.Outcomes)
            {
                if (!actionsByOutcome.TryGetValue(outcomeData.outcome_id, out List<DialogueOutcomeAction> actions))
                {
                    actions = new List<DialogueOutcomeAction>();
                    actionsByOutcome.Add(outcomeData.outcome_id, actions);
                }

                DialogueOutcomeAction action = new DialogueOutcomeAction(
                    outcomeData.action_type,
                    outcomeData.target_id);

                actions.Add(action);
            }

            Dictionary<string, DialogueOutcome> result = new();

            foreach (KeyValuePair<string, List<DialogueOutcomeAction>> pair in actionsByOutcome)
            {
                DialogueOutcome outcome = new DialogueOutcome(
                    pair.Key,
                    pair.Value);

                result.Add(outcome.Id, outcome);
            }

            return result;
        }

        private Dictionary<string, List<DialogueChoice>> BuildChoices(
            DialogueJsonData data)
        {
            Dictionary<string, List<DialogueChoice>> result = new();

            foreach (DialogueChoiceJsonEntry choiceData in data.Choices)
            {
                string nodeKey = CreateNodeKey(
                    choiceData.dialogue_id,
                    choiceData.node_id);

                if (!result.TryGetValue(nodeKey, out List<DialogueChoice> choices))
                {
                    choices = new List<DialogueChoice>();
                    result.Add(nodeKey, choices);
                }

                choices.Add(new DialogueChoice(
                    choiceData.choice_id,
                    choiceData.text_key,
                    choiceData.next_node_id,
                    choiceData.outcome_id));
            }

            return result;
        }

        private Dictionary<string, List<DialogueNodeJsonEntry>> GroupNodesByDialogue(
            DialogueJsonData data)
        {
            Dictionary<string, List<DialogueNodeJsonEntry>> result = new();

            foreach (DialogueNodeJsonEntry nodeData in data.Nodes)
            {
                if (!result.TryGetValue(
                        nodeData.dialogue_id,
                        out List<DialogueNodeJsonEntry> nodes))
                {
                    nodes = new List<DialogueNodeJsonEntry>();
                    result.Add(nodeData.dialogue_id, nodes);
                }

                nodes.Add(nodeData);
            }

            return result;
        }

        private static string CreateNodeKey(
            string dialogueId,
            string nodeId)
        {
            return $"{dialogueId}:{nodeId}";
        }
    }
}
