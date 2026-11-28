package com.ozkullar.symbiosis.profile;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.media.ExifInterface;
import android.net.Uri;
import android.os.Bundle;

import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;

public final class PhotoPickerActivity extends Activity {
    private static final int PICK_IMAGE = 7401;
    private static final int MAX_DECODE_SIDE = 2048;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        if (savedInstanceState == null) openPicker();
    }

    private void openPicker() {
        try {
            Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
            intent.addCategory(Intent.CATEGORY_OPENABLE);
            intent.setType("image/*");
            intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            startActivityForResult(intent, PICK_IMAGE);
        } catch (Exception error) {
            PhotoPickerBridge.deliverError("picker_open_failed", error);
            finish();
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != PICK_IMAGE) return;
        if (resultCode != RESULT_OK || data == null || data.getData() == null) {
            PhotoPickerBridge.deliverCancelled();
            finish();
            return;
        }

        Uri uri = data.getData();
        new Thread(() -> process(uri), "ProfilePhotoPicker").start();
    }

    private void process(Uri uri) {
        Bitmap decoded = null;
        Bitmap oriented = null;
        Bitmap scaled = null;
        try {
            int orientation = readOrientation(uri);
            BitmapFactory.Options bounds = new BitmapFactory.Options();
            bounds.inJustDecodeBounds = true;
            try (InputStream stream = getContentResolver().openInputStream(uri)) {
                BitmapFactory.decodeStream(stream, null, bounds);
            }
            if (bounds.outWidth <= 0 || bounds.outHeight <= 0) throw new IllegalArgumentException("Unsupported image dimensions.");

            int sample = 1;
            while (Math.max(bounds.outWidth / sample, bounds.outHeight / sample) > MAX_DECODE_SIDE) sample *= 2;
            BitmapFactory.Options options = new BitmapFactory.Options();
            options.inSampleSize = sample;
            options.inPreferredConfig = Bitmap.Config.ARGB_8888;
            try (InputStream stream = getContentResolver().openInputStream(uri)) {
                decoded = BitmapFactory.decodeStream(stream, null, options);
            }
            if (decoded == null) throw new IllegalArgumentException("Image decoder returned no bitmap.");

            oriented = applyOrientation(decoded, orientation);
            int longest = Math.max(oriented.getWidth(), oriented.getHeight());
            if (longest > MAX_DECODE_SIDE) {
                float scale = MAX_DECODE_SIDE / (float) longest;
                scaled = Bitmap.createScaledBitmap(oriented,
                    Math.max(1, Math.round(oriented.getWidth() * scale)),
                    Math.max(1, Math.round(oriented.getHeight() * scale)), true);
            } else {
                scaled = oriented;
            }

            File output = File.createTempFile("profile-photo-", ".jpg", getCacheDir());
            try (FileOutputStream stream = new FileOutputStream(output)) {
                if (!scaled.compress(Bitmap.CompressFormat.JPEG, 94, stream))
                    throw new IllegalStateException("JPEG encoder failed.");
            }
            String path = output.getAbsolutePath();
            runOnUiThread(() -> {
                PhotoPickerBridge.deliverSuccess(path);
                finish();
            });
        } catch (Throwable error) {
            runOnUiThread(() -> {
                PhotoPickerBridge.deliverError("image_decode_failed", error);
                finish();
            });
        } finally {
            if (scaled != null && scaled != oriented) scaled.recycle();
            if (oriented != null && oriented != decoded) oriented.recycle();
            if (decoded != null) decoded.recycle();
        }
    }

    private int readOrientation(Uri uri) {
        try (InputStream stream = getContentResolver().openInputStream(uri)) {
            ExifInterface exif = new ExifInterface(stream);
            return exif.getAttributeInt(ExifInterface.TAG_ORIENTATION, ExifInterface.ORIENTATION_NORMAL);
        } catch (Exception ignored) {
            return ExifInterface.ORIENTATION_NORMAL;
        }
    }

    private static Bitmap applyOrientation(Bitmap source, int orientation) {
        Matrix matrix = new Matrix();
        switch (orientation) {
            case ExifInterface.ORIENTATION_FLIP_HORIZONTAL: matrix.setScale(-1f, 1f); break;
            case ExifInterface.ORIENTATION_ROTATE_180: matrix.setRotate(180f); break;
            case ExifInterface.ORIENTATION_FLIP_VERTICAL: matrix.setScale(1f, -1f); break;
            case ExifInterface.ORIENTATION_TRANSPOSE: matrix.setRotate(90f); matrix.postScale(-1f, 1f); break;
            case ExifInterface.ORIENTATION_ROTATE_90: matrix.setRotate(90f); break;
            case ExifInterface.ORIENTATION_TRANSVERSE: matrix.setRotate(-90f); matrix.postScale(-1f, 1f); break;
            case ExifInterface.ORIENTATION_ROTATE_270: matrix.setRotate(-90f); break;
            default: return source;
        }
        return Bitmap.createBitmap(source, 0, 0, source.getWidth(), source.getHeight(), matrix, true);
    }
}
