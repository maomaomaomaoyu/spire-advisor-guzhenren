import unittest

from guzhenren_advisor.audit import audit_ids, vocabulary_entries


class VocabularyAuditTests(unittest.TestCase):
    def test_reads_spireadvisor_categories_and_finds_unknown_tokens(self):
        vocab = vocabulary_entries({
            "categories": {
                "card": {"entries": ["<PAD>", "STRIKE"]},
                "character": {"entries": ["IRONCLAD"]},
            }
        })
        report = audit_ids(vocab, {
            "cards": ["STRIKE", "GU_ZHEN_REN_CARD"],
            "relics": ["GU_RELIC"],
            "actions": [],
        })
        self.assertEqual(report, {
            "cards": ["GU_ZHEN_REN_CARD"],
            "relics": ["GU_RELIC"],
            "actions": [],
        })

    def test_invalid_vocabulary_fails_clearly(self):
        with self.assertRaisesRegex(ValueError, "categories"):
            vocabulary_entries({"vocab": []})

    def test_invalid_identifier_group_fails_clearly(self):
        with self.assertRaisesRegex(ValueError, "cards"):
            audit_ids({"STRIKE"}, {"cards": "STRIKE"})


if __name__ == "__main__":
    unittest.main()
