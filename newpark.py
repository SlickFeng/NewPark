from __future__ import annotations


class UnifiedParkingLot:
    def __init__(self, total_slots: int) -> None:
        if total_slots <= 0:
            raise ValueError("total_slots must be greater than 0")
        self._total_slots = total_slots
        self._plate_to_slot: dict[str, int] = {}
        self._available_slots = list(range(1, total_slots + 1))

    @property
    def total_slots(self) -> int:
        return self._total_slots

    @property
    def occupied_slots(self) -> int:
        return len(self._plate_to_slot)

    @property
    def available_slots(self) -> int:
        return self._total_slots - self.occupied_slots

    def park(self, plate: str) -> int:
        normalized = plate.strip()
        if not normalized:
            raise ValueError("plate must not be empty")
        if normalized in self._plate_to_slot:
            raise ValueError(f"vehicle {normalized!r} is already parked")
        if not self._available_slots:
            raise OverflowError("parking lot is full")

        slot = self._available_slots.pop(0)
        self._plate_to_slot[normalized] = slot
        return slot

    def leave(self, plate: str) -> int:
        normalized = plate.strip()
        if normalized not in self._plate_to_slot:
            raise KeyError(f"vehicle {normalized!r} is not parked")

        slot = self._plate_to_slot.pop(normalized)
        self._available_slots.append(slot)
        self._available_slots.sort()
        return slot

    def slot_for(self, plate: str) -> int | None:
        return self._plate_to_slot.get(plate.strip())

    def snapshot(self) -> dict[str, int]:
        return dict(self._plate_to_slot)
