import unittest

from newpark import UnifiedParkingLot


class UnifiedParkingLotTests(unittest.TestCase):
    def test_park_and_leave(self) -> None:
        lot = UnifiedParkingLot(2)

        self.assertEqual(lot.park("A-001"), 1)
        self.assertEqual(lot.park("A-002"), 2)
        self.assertEqual(lot.occupied_slots, 2)
        self.assertEqual(lot.available_slots, 0)

        self.assertEqual(lot.leave("A-001"), 1)
        self.assertEqual(lot.park("A-003"), 1)

    def test_cannot_duplicate_or_overflow(self) -> None:
        lot = UnifiedParkingLot(1)
        lot.park("A-001")

        with self.assertRaises(ValueError):
            lot.park("A-001")

        with self.assertRaises(OverflowError):
            lot.park("A-002")

    def test_invalid_or_unknown_vehicle(self) -> None:
        lot = UnifiedParkingLot(1)

        with self.assertRaises(ValueError):
            lot.park("   ")

        with self.assertRaises(KeyError):
            lot.leave("A-001")


if __name__ == "__main__":
    unittest.main()
