import json
from types import SimpleNamespace
import unittest

from notebook import select_immutable_payload


class ImmutablePublicationTests(unittest.TestCase):
    def test_new_blob_does_not_read_or_rewrite_existing_content(self):
        payload = b'{"publishedAt":"now","stock":100}'
        def unexpected_read():
            self.fail("A new blob must not read an existing release.")
        self.assertEqual(payload, select_immutable_payload(
            SimpleNamespace(status_code=201, headers={}), payload, unexpected_read))

    def test_conditional_and_hns_already_exists_preserve_original_bytes(self):
        existing = b'{"publishedAt":"original","stock":100}'
        payload = b'{"publishedAt":"retry","stock":100}'
        for status, headers in ((412, {}), (409, {"x-ms-error-code": "BlobAlreadyExists"})):
            self.assertEqual(existing, select_immutable_payload(
                SimpleNamespace(status_code=status, headers=headers), payload, lambda: existing))

    def test_unrelated_conflicts_are_not_treated_as_idempotent_success(self):
        for headers in ({}, {"x-ms-error-code": "LeaseIdMissing"}):
            with self.assertRaisesRegex(RuntimeError, "publication conflict"):
                select_immutable_payload(SimpleNamespace(status_code=409, headers=headers), b"{}", lambda: b"{}")

    def test_changed_content_is_rejected_even_when_blob_already_exists(self):
        existing = json.dumps({"publishedAt": "original", "stock": 100}).encode()
        payload = json.dumps({"publishedAt": "retry", "stock": 101}).encode()
        with self.assertRaisesRegex(RuntimeError, "different content"):
            select_immutable_payload(SimpleNamespace(status_code=409, headers={
                "x-ms-error-code": "BlobAlreadyExists"}), payload, lambda: existing)


if __name__ == "__main__":
    unittest.main()
