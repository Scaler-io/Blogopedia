'use client';

import { useId, useState } from 'react';
import { MediaUploadError, uploadMedia } from './upload-media';
import type { MediaAsset, MediaKind } from './types';
import styles from './media-upload.module.scss';

export interface MediaUploadProps {
  kind: MediaKind;
  accept: string;
  label: string;
  value?: MediaAsset | null;
  onUploaded?: (asset: MediaAsset) => void;
}

export function MediaUpload({ kind, accept, label, value = null, onUploaded }: MediaUploadProps) {
  const inputId = useId();
  const [asset, setAsset] = useState<MediaAsset | null>(value);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function onChange(fileList: FileList | null) {
    const file = fileList?.[0];
    if (!file) {
      return;
    }

    setBusy(true);
    setError(null);
    try {
      const uploaded = await uploadMedia(file, kind);
      setAsset(uploaded);
      onUploaded?.(uploaded);
    } catch (caught) {
      const message =
        caught instanceof MediaUploadError ? caught.message : 'The media upload failed.';
      setError(message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={`bp-card ${styles.panel}`}>
      <div className="bp-field">
        <label htmlFor={inputId}>{label}</label>
        <input
          id={inputId}
          className="bp-input"
          type="file"
          accept={accept}
          disabled={busy}
          onChange={(event) => void onChange(event.target.files)}
        />
      </div>
      {busy ? <p className="bp-muted">Uploading…</p> : null}
      {error ? (
        <p className="bp-alert bp-alert-danger" role="alert">
          {error}
        </p>
      ) : null}
      {asset ? (
        <p className={styles.ready}>
          Ready: {asset.fileName}
          {asset.thumbnailUrl ? (
            // SAS redirects leave the app origin, so a plain image tag is used.
            // eslint-disable-next-line @next/next/no-img-element
            <img src={asset.thumbnailUrl} alt="" className={styles.preview} />
          ) : null}
        </p>
      ) : null}
    </div>
  );
}
