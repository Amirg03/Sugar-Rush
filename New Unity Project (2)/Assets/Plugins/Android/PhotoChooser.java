package com.sugarrush;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.os.Bundle;
import com.unity3d.player.UnityPlayer;
import java.io.*;

public class PhotoChooser extends Fragment {
    public static void open(final String receiver) {
        final Activity activity = UnityPlayer.currentActivity;
        activity.runOnUiThread(() -> {
            PhotoChooser fragment = new PhotoChooser();
            Bundle args = new Bundle();
            args.putString("receiver", receiver);
            fragment.setArguments(args);
            activity.getFragmentManager().beginTransaction().add(fragment, receiver).commitAllowingStateLoss();
        });
    }
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        if (state != null) return;
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.setType("image/*");
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.putExtra(Intent.EXTRA_MIME_TYPES, new String[]{"image/jpeg", "image/png"});
        try { startActivityForResult(intent, 1); } catch (RuntimeException e) { finish("!read"); }
    }
    @Override public void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (result != Activity.RESULT_OK || data == null || data.getData() == null) { finish(""); return; }
        File file = null;
        try (InputStream input = getActivity().getContentResolver().openInputStream(data.getData())) {
            file = File.createTempFile("sugar-photo-", ".img", getActivity().getCacheDir());
            try (OutputStream output = new FileOutputStream(file)) {
                byte[] buf = new byte[16384];
                int n, total = 0;
                while ((n = input.read(buf)) != -1) {
                    total += n;
                    if (total > 16*1024*1024) throw new IOException("size");
                    output.write(buf, 0, n);
                }
            }
            finish(file.getAbsolutePath());
        } catch (Exception e) {
            if (file != null) file.delete();
            finish("size".equals(e.getMessage()) ? "!size" : "!read");
        }
    }
    void finish(String path) {
        UnityPlayer.UnitySendMessage(getArguments().getString("receiver"), "Receive", path);
        if (getFragmentManager() != null)
            getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }
}
