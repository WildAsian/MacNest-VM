# Engine Patches (`v2.3`)

This directory contains the unified diffs applied to the upstream open-source engine components bundled in the **MacVMStudio by HauTranVN v2.3** release:

1. **`metal2vulkan-blender-f32-predicate.patch`**
   - Upstream base: [`steelbrain/metal2vulkan`](https://github.com/steelbrain/metal2vulkan) commit `fc9c99916d18c502a47df65394274e8531c3d413`
   - Fixes `f32` predicate / shader lowering issues in Metal AIR translation so **Blender, Cinema 4D (C4D), and Photoshop** render reliably over Vulkan without shader compilation crashes.

2. **`reims-vgpu.patch`**
   - Upstream base: [`steelbrain/reims-vgpu`](https://github.com/steelbrain/reims-vgpu) commit `bef77deafdf4d057a06133743fbb872c180395e0`
   - Adds full **HiDPI / Retina (2x)** display mode enumeration, fixes **SDL3 mouse capture / cursor boundary** reporting inside macOS, and optimizes **Vulkan swapchain** presentation & `rt_platform` memory behavior.

3. **`qemu.patch`**
   - Upstream base: QEMU submodule vendored in `steelbrain/reims-vgpu` (`vendor/qemu`)
   - Fixes Windows build without Developer Mode (`winerror 1314` fallback copy in `scripts/symlink-install-tree.py`) and improves Windows host main-loop socket polling in `util/main-loop.c`.

> Note: Local Cargo `[patch]` path overrides used during local compilation are intentionally excluded from `reims-vgpu.patch`.

## Windows Radeon staging experiment

Apply [`reims-windows-radeon-staging.patch`](reims-windows-radeon-staging.patch) to the Reims commit listed above, after `reims-vgpu.patch`. It adds an opt-in runtime test for the RX 6700S (`1002:73ef`) and Radeon integrated GPU (`1002:1681`). On Windows, `MACVM_RADEON_HOST_IMPORT=scanout` stages writable scanout imports through the existing copy path. `MACVM_RADEON_HOST_IMPORT=all` also stages other writable host-page imports. The host still submits Metal work through Vulkan, and the copy path syncs CPU writes before submission and merges GPU writes at completion.

On AMD driver 26.11.2, both Tahoe test guests still hit `VK_ERROR_DEVICE_LOST`. The RX 6700S test staged scanout imports and the integrated Radeon test staged writable imports. Reims counted the staged imports in both tests, and both stopped presenting before the desktop. The installer uses the existing engine.

A separate diagnostic build used Reims' existing shader to render the boot framebuffer into the swapchain. Both GPUs still reported a read from an invalid address at `vkQueueSubmit2` on the shader path. Khronos core and synchronization validation on the RX 6700S did not log a validation error before device loss. The RX 6700S also reproduced with the OBS and AMD switchable-graphics implicit layers suppressed for the test process.

## Windows Radeon dedicated Vulkan image allocation experiment

[metal2vulkan-windows-dedicated-images.patch](metal2vulkan-windows-dedicated-images.patch) targets metal2vulkan `0b0ac58eb0f69ed3b37007fbdf3b135a46f90699` from Reims `3731afd9b13416a24f74ec27a90b3913aef2dcc0`. On Windows, `MACVM_RADEON_DEDICATED_IMAGES=1` sends runtime-owned optimal images through Vulkan's existing dedicated allocation path. Explicitly placed Metal heap textures and imported images keep their existing bindings.

On driver 26.11.2, the RX 6700S test reached 7,633 presents after the first and the integrated Radeon test reached 2,330 with the experiment enabled. Neither run reported device loss while observed. The rendered desktop still read back as 2,544 by 1,432 black pixels on both GPUs. This is an experimental workaround for the observed device loss and provides no verified desktop or application compatibility.

The unmodified 0b0ac58 runtime on the RX 6700S also reproduced `READ_INVALID 0x203788000` with `REIMS_VGPU_WINDOW=0`. The in-flight work was a guest render pass, with render pipeline `0x10000000030`. This isolates the reproduction from the host window's swapchain.

With dedicated images active, using unplaced per-shape images on the RX 6700S still produced a black readback. Switching both GPUs to the existing buffer-backed IOSurface cache also produced black readbacks. The installer was kept on its original engine.

A follow-up test kept dedicated images and used the Vulkan runtime's shadow-copy path for reading render attachments. Both GPUs reported `attachment_reads true, feedback_loop false`, selected IOSurface 2, and returned entirely black 2544×1432 QMP screenshots. Neither test logged `VK_ERROR_DEVICE_LOST` during observation. Combining the shadow path with the legacy buffer-backed IOSurface cache on the RX 6700S still produced a black screenshot and rejected `Draw-AttachmentRead` for `fixed_vert_lpf_gen` / `fixed_frag_lpf_cpf`. The cause of the black frame with the default per-shape IOSurface cache remains unconfirmed. Tahoe desktop effects and application performance could not be verified on either Radeon GPU, so this experiment was excluded from the installer.

## Tahoe WindowServer and IOSurface readback

The Tahoe 26.7.3 VMware SVGA baseline reached the desktop with WindowServer's software compositor. Unified logs exported from the read-only RX 6700S and Radeon integrated test volumes show that WindowServer found the Reims accelerator on both. The display-mode warnings also appear in the working baseline. Older Radeon boots logged Metal command buffers discarded during GPU recovery. Those entries precede the dedicated-allocation reproduction and do not establish the cause of its black frames.

The diagnostic build retained dedicated image allocations and the default render paths. On both Radeon GPUs, Reims selected IOSurface 2, the panel was awake, and a GPU blit from the 2544×1432 BGRA IOSurface into a readback texture gave zero nonblack pixels. The normal display readback also gave zero nonblack pixels. The readback overwrote its sentinel, confirming that the raw pixel read completed. This narrows the failure to the production or synchronization of the source surface before the final display conversion and Windows swapchain. The failing producer or dependency is still unconfirmed.

Repeating the RX 6700S test without a Windows presentation window produced the same raw and composed black output at 1920×1080. None of these three diagnostic runs logged `VK_ERROR_DEVICE_LOST`. The probe is an opt-in local diagnostic and was excluded from the installer.

## Tahoe render-command and completion tracing

The private local Metal call recordings on both Radeon GPUs connect the presented IOSurface to `drawPrimitives:vertexStart:vertexCount:` in `ViewportToNDC` / `GPUPass`. Its fragment texture at slot 0 is a view of the intermediate image written by `drawIndexedPrimitives:` in `fixed_vert_lpf_spc` / `fixed_frag_lpf_cpf`. Some earlier frames also show `UberCompositeVertex` / `UberCompositeFragment` writing a displayed texture. Reims' present timing confirms that the frames which waited for their last reported writer were shown after that writer's completion was posted. The traces also identify the events the submission encodes, but carry no pixel readback of every private intermediate image. The traces alone cannot assign the failure to a specific shader or intermediate image barrier.

An opt-in diagnostic added a Vulkan memory barrier before each render pass to make previous GPU writes visible to the render pass. Both GPUs still presented entirely black 2544×1432 IOSurfaces with the panel awake and the dedicated-allocation workaround enabled. Neither run logged `VK_ERROR_DEVICE_LOST`. The experimental barrier was excluded from the installer.

Standalone replay on the verified RX 6700S and integrated Radeon devices recorded two pipeline-ID gaps and stopped with `DeviceLost` before the first captured present or any of the requested attachment dumps. Those replay results do not provide pixel evidence about the intermediate texture in the VM. Tahoe desktop, effects and application responsiveness remain unverified with Reims on these devices.

## Live GPUPass input and output

An opt-in probe copied fragment texture slot 0 and color attachment 0 immediately after each selected one-draw `GPUPass` encoder ended, in the same GPU command buffer. It read both copies after completion and verified that the GPU overwrote the staging buffers. On each Radeon GPU, six 2544×1432 samples had zero nonblack input pixels and zero nonzero-alpha input pixels. The first input was BGRA8 and the next five were BGR10A2. All six BGRA8 outputs on each GPU had zero nonblack pixels and 3,643,008 pixels with nonzero alpha. These captures put the missing color before `GPUPass`. They do not establish why the preceding Core Animation draw leaves the input empty.

The recorded CPU-visible index range for one preceding draw was present on both recordings with four nonzero bytes out of twelve. A follow-up build kept dedicated images and used the existing copy-and-merge mechanism for writable guest-page imports on the two Radeon GPUs. Both runs reached `VK_ERROR_DEVICE_LOST` at `vkQueueSubmit2` before producing a desktop. This does not resolve the earlier black-frame reproduction. The probe and guest-page staging experiment were excluded from the installer.

## Core Animation draw inputs and output

With dedicated allocations active, a diagnostic blit copied the GPU-side index buffer, vertex buffer and BGR10A2 color attachment after selected Core Animation draws in the same command buffer. On both GPUs, all six reads returned the expected indices `[0, 1, 2, 2, 3, 0]` and nonzero vertex data. The 2544×1432 attachment was still fully transparent black. A separate RX 6700S run with Vulkan synchronization validation enabled reproduced the same output without a reported validation error or device loss during observation.

The recorded RX 6700S draw used a full-frame viewport and scissor. Its recorded transform and positions form a quad spanning the target when evaluated on the CPU. The specialized vertex and fragment shaders compiled against a known RDNA2 profile, and `spirv-val` accepted both modules for Vulkan 1.2 and 1.4. This checks compilation and the recorded inputs. It leaves the runtime buffer bindings, shader execution and sampled texture contents to be verified on the Windows drivers.

Fresh Reims pipeline caches populated on both GPUs. The live readbacks found zero color and alpha in every sampled fragment input at slots 3 and 4, including RGBA16Unorm and RGBA16Float, with the staging sentinels overwritten. The Core Animation target and the QMP screenshot stayed black on both GPUs. The RX 6700S recording also shows nonzero CPU-visible bytes in two 4 KiB no-copy buffers used by earlier textures in this producer chain. A standalone Windows Vulkan test on each Radeon successfully read back the expected bytes from host-imported BGRA8 and RGBA16Float textures and their source buffers across two CPU writes. That test establishes the standalone path for those inputs. It leaves the behavior of those buffers in the guest rendering sequence open.

A VM experiment enabled staging only for 4 KiB buffers that reached the host-pointer import path through `newBufferWithDescriptor:`. Both VMs still presented black frames and the staging counter stayed absent. The measurements did not exercise the experimental branch, so they cannot assess staging for already mapped guest buffers.

An isolated Windows replay reconstructed a Core Animation draw that fills one RGBA16Unorm source texture without sampling another texture. On separate fresh Vulkan devices, both Radeons returned zero samples passing rasterization and zero attachment alpha with the recorded geometry, with shared or Managed buffers, and with synthetic geometry and inline transform data. A control shader in the same render setup wrote 942,080 visible pixels to both RGBA16Unorm and BGRA8 on each GPU. Adding a buffer-backed vertex transform to the control reproduced zero visible samples on both GPUs.

The shader reported the correct 64-bit Vulkan buffer address on both GPUs. At that address, a shader read returned different bytes than the known CPU matrix word `0x3f800000`. The mismatch persisted with scalar and vector loads, volatile loads, a constant-folded address offset and 16-byte push data. GPU-assisted validation on the RX 6700S stopped with an internal submission error before reporting on the access. This narrows the failure to the shader's physical buffer load or its visibility. The working graphics configuration remains unverified.

## Radeon physical buffer address addition

A standalone Vulkan vertex shader reproduced the wrong read on both devices when it used a 64-bit addition to form the address consumed by `OpConvertUToPtr`. The same shader read the correct value when given the final address directly or when emitting the sum as two 32-bit words with an explicit carry. An independent read-only decoration test returned the correct value and a 64-bit constant offset still reproduced the wrong result.

[metal2vulkan-physical-buffer-address-carry.patch](metal2vulkan-physical-buffer-address-carry.patch) emits the split sum for direct physical buffer accesses. It retains wrapping address arithmetic, existing bounds checks and alignment, and increments the shader semantics version to invalidate previously generated code. With the patch and dedicated allocations enabled, the native Metal2Vulkan test read the four expected matrix bytes on both GPUs. The captured Core Animation draw went from zero visible samples to 3,643,008 and wrote nonzero alpha at each visible pixel. This verifies the isolated draw on both Windows Radeon drivers.

On the RX 6700S and integrated Radeon, Tahoe booted to its rendered login screen at 2544×1432 with dedicated allocations and the address-addition patch enabled. GPU readbacks found 3,643,008 nonblack pixels in the Core Animation target, GPUPass input and output, and IOSurface scanout. Both QMP screenshots showed the login wallpaper and controls. Neither test logged device loss through that point. The RX 6700S VM was stopped before starting the integrated Radeon test.

After guest login on both GPUs, `system_profiler` identified the Reims display and Metal 3 at 2544×1432 with a 120 Hz display mode. The desktop rendered its translucent Dock and widgets. Finder opened Applications, System Settings displayed its General pane, and TextEdit saved a scratch document whose contents Terminal read back. Finder icons populated gradually during the first visit. Across 159 interactive presents on the integrated Radeon, median host time from accepting a present to showing it was 0.68 ms and the 95th percentile was 3.60 ms. Across 235 presents on the RX 6700S, the corresponding times were 0.67 ms and 3.08 ms. Neither interaction sequence logged device loss. The RX 6700S desktop run had the image readback probes disabled.

The Radeon installer ships the QEMU binary, shader compiler and `reims-ctl` used in the VM tests. MacVMStudio requests dedicated images for explicitly selected PCI IDs `1002:73ef` and `1002:1681`, and when automatic selection sees only those devices. A fresh Windows test-profile install completed and all three installed binaries matched the test binaries by SHA-256. The installed commands started, and `reims-ctl gpus` listed both physical Radeon devices. Other GPUs and older CPUs did not receive physical testing in this release.

The driver compatibility update refreshes Reims adapter indices at VM launch. A renamed Vulkan manifest preserves a saved adapter when its PCI ID still matches uniquely. A legacy engine can start without the `--env` option when the Radeon workaround is unnecessary. The compatibility tests exercise reordered adapters, renamed manifests, ambiguous PCI IDs, and the option syntax of legacy and current engines. A repeat of the native texture and physical-buffer readback tests passed on both Radeon devices with AMD driver 26.11.2. The existing guest logs still include WHPX CPU-feature warnings and brief surface-order waits during integrated Radeon startup. Both sessions reached their desktops and no device loss was reported.

## Windows Radeon WindowServer pipeline preparation

[metal2vulkan-windows-amd-compositor.patch](metal2vulkan-windows-amd-compositor.patch)
targets metal2vulkan commit 0b0ac58eb0f69ed3b37007fbdf3b135a46f90699.
The Windows AMD proprietary Vulkan driver can spend several seconds creating
Core Animation's full-screen LPF pipeline. Other queues then wait to access the same IOSurface.
The runtime uses the fast pipeline creation flag for the observed shader pair and
prepares its later output formats once per device using the normal render pipeline cache.
The Metal shaders and IOSurface ordering stay enabled.

Both Tahoe test desktops ran the same QEMU candidate for five minutes each,
with a new Reims pipeline-cache directory per GPU. The system AMD driver
cache was retained. Reims reported no surface-order wait of 2 seconds or
more and no device loss. The longest waits were 1.85 seconds on RX 6700S
and 0.41 seconds on the integrated Radeon, on driver 26.11.2. The desktop
kept Metal acceleration, translucent elements and Mission Control.
