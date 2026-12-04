/*
 * KMDF/VHF implementation entry point placeholder.
 *
 * This file is intentionally not a loadable driver. The complete implementation
 * must define a real HID report descriptor, secure device interface, validated
 * IOCTL/report queue, VhfCreate/VhfStart lifecycle and VhfDelete cleanup.
 *
 * VHF API lifecycle (documented):
 *   - Create the KMDF device with WdfDeviceCreate.
 *   - Initialize VHF_CONFIG with VHF_CONFIG_INIT.
 *   - Call VhfCreate at PASSIVE_LEVEL.
 *   - Call VhfStart after configuration is complete.
 *   - Submit HID input reports with VhfReadReportSubmit.
 *   - Call VhfDelete during cleanup.
 *
 * See the Microsoft VHF documentation linked in README.md.
 */
#include <ntddk.h>
#include <wdf.h>
#include <vhf.h>

DRIVER_INITIALIZE DriverEntry;

NTSTATUS DriverEntry(PDRIVER_OBJECT DriverObject, PUNICODE_STRING RegistryPath)
{
    UNREFERENCED_PARAMETER(DriverObject);
    UNREFERENCED_PARAMETER(RegistryPath);
    // TODO: Initialize WDF_DRIVER_CONFIG and register EvtDeviceAdd.
    return STATUS_NOT_SUPPORTED;
}
