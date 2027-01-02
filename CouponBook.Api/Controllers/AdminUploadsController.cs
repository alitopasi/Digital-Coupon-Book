using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiaSharp;

namespace CouponBook.Api.Controllers;

[ApiController]
[Route("api/admin/uploads")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminUploadsController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;

    private readonly ILogger<AdminUploadsController> _logger;

    // Maximum upload size: 12 MB

    private const long MaxFileSize =
        12 * 1024 * 1024;

    // Maximum decoded image dimensions

    private const int MaxDimension = 8192;

    private const long MaxPixels = 16_000_000;

    // Maximum output dimensions

    private const int OutputMaxDimension = 1280;

    // Allowed upload folders

    private static readonly HashSet<string> AllowedFolders =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "vouchers",
            "books",
            "providers",
            "categories",
            "banners"
        };

    public AdminUploadsController(
        IWebHostEnvironment environment,
        ILogger<AdminUploadsController> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    // ==============================
    // Upload Image
    // ==============================

    [HttpPost("{folder}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(13 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(
        [FromRoute] string folder,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        // Validate folder

        folder = folder.Trim().ToLowerInvariant();

        if (!AllowedFolders.Contains(folder))
        {
            return BadRequest(new
            {
                code = "invalid_upload_folder"
            });
        }

        // Validate file

        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                code = "image_required"
            });
        }

        // Validate file size

        if (file.Length > MaxFileSize)
        {
            return BadRequest(new
            {
                code = "image_size_exceeded",
                maxSizeMB = 12
            });
        }

        string? temporaryPath = null;

        try
        {
            // Read image

            await using var inputStream =
                file.OpenReadStream();

            using var codec =
                SKCodec.Create(inputStream);

            if (codec == null)
            {
                return BadRequest(new
                {
                    code = "invalid_image"
                });
            }

            // Validate actual image format

            var format = codec.EncodedFormat;

            if (format != SKEncodedImageFormat.Jpeg &&
                format != SKEncodedImageFormat.Png &&
                format != SKEncodedImageFormat.Webp)
            {
                return BadRequest(new
                {
                    code = "unsupported_image_format",
                    allowedFormats = new[]
                    {
                        "JPG",
                        "JPEG",
                        "PNG",
                        "WEBP"
                    }
                });
            }

            // Validate original dimensions

            var width = codec.Info.Width;
            var height = codec.Info.Height;

            if (width <= 0 ||
                height <= 0 ||
                width > MaxDimension ||
                height > MaxDimension ||
                (long)width * height > MaxPixels)
            {
                return BadRequest(new
                {
                    code = "invalid_image_dimensions"
                });
            }

            // Decode image

            var imageInfo = new SKImageInfo(
                width,
                height,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            using var bitmap =
                new SKBitmap(imageInfo);

            if (bitmap.GetPixels() == IntPtr.Zero)
            {
                return StatusCode(500, new
                {
                    code = "image_allocation_failed"
                });
            }

            var decodeResult = codec.GetPixels(
                imageInfo,
                bitmap.GetPixels());

            if (decodeResult != SKCodecResult.Success)
            {
                return BadRequest(new
                {
                    code = "image_decode_failed"
                });
            }

            // Calculate output dimensions

            var scale = Math.Min(
                1.0,
                (double)OutputMaxDimension /
                Math.Max(width, height));

            var outputWidth = Math.Max(
                1,
                (int)Math.Round(width * scale));

            var outputHeight = Math.Max(
                1,
                (int)Math.Round(height * scale));

            // Resize image

            using var outputBitmap = new SKBitmap(
                outputWidth,
                outputHeight,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            using (var canvas = new SKCanvas(outputBitmap))
            {
                canvas.Clear(SKColors.Transparent);

                using var sourceImage =
                    SKImage.FromBitmap(bitmap);

                var destination = new SKRect(
                    0,
                    0,
                    outputWidth,
                    outputHeight);

                canvas.DrawImage(
                    sourceImage,
                    destination,
                    new SKSamplingOptions(
                        SKFilterMode.Linear,
                        SKMipmapMode.None));

                canvas.Flush();
            }

            // Convert image to WebP

            using var image =
                SKImage.FromBitmap(outputBitmap);

            using var encodedImage = image.Encode(
                SKEncodedImageFormat.Webp,
                82);

            if (encodedImage == null ||
                encodedImage.Size == 0)
            {
                return StatusCode(500, new
                {
                    code = "image_encoding_failed"
                });
            }

            // Create upload directory

            var uploadDirectory = Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "uploads",
                folder);

            Directory.CreateDirectory(uploadDirectory);

            // Generate unique file name

            var fileName =
                $"{Guid.NewGuid():N}.webp";

            var filePath = Path.Combine(
                uploadDirectory,
                fileName);

            temporaryPath = filePath + ".tmp";

            // Save image

            await System.IO.File.WriteAllBytesAsync(
                temporaryPath,
                encodedImage.ToArray(),
                cancellationToken);

            System.IO.File.Move(
                temporaryPath,
                filePath);

            temporaryPath = null;

            // Generate relative image URL

            var imageUrl =
                $"/uploads/{folder}/{fileName}";

            return StatusCode(201, new
            {
                message = "Image uploaded successfully",

                url = imageUrl,

                fileName,

                folder,

                contentType = "image/webp",

                originalSize = file.Length,

                compressedSize = encodedImage.Size,

                width = outputWidth,

                height = outputHeight
            });
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to upload image to {Folder}",
                folder);

            return StatusCode(500, new
            {
                code = "image_upload_failed"
            });
        }
        finally
        {
            if (temporaryPath != null)
            {
                try
                {
                    System.IO.File.Delete(temporaryPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to remove temporary image");
                }
            }
        }
    }
}