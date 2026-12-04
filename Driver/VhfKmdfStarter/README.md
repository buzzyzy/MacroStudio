# KMDF + VHF driver starter

This folder reserves the kernel-driver boundary for the next implementation stage.

The supported Windows architecture is a KMDF HID source driver that calls `VhfCreate`, `VhfStart`, and `VhfReadReportSubmit`. Microsoft documents that VHF is a kernel-mode HID source framework and that the source driver links against `VhfKm.lib`.

This starter deliberately does not include a loadable driver binary or a pretend-complete INF. Before it can safely be installed, implement:
1. A HID report descriptor with separate mouse and keyboard top-level collections (report IDs).
2. A secure device interface and IOCTL contract for submitting bounded HID input reports.
3. Validation of report IDs, lengths, key usages, button masks and movement ranges.
4. A serialized report queue and correct lifetime/synchronization around `VhfReadReportSubmit`.
5. `VhfDelete` cleanup, PnP/power handling, INF packaging and signing.

The app's current `IInputBackend` is the integration seam. A later `VhfDeviceBackend` should open only this driver's device interface and send validated report packets. Do not use class filters, undocumented kernel interfaces, or kernel patching.

Reference: https://learn.microsoft.com/windows-hardware/drivers/hid/virtual-hid-framework--vhf-
