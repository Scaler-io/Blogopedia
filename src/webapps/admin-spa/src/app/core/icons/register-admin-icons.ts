import { inject } from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import { ADMIN_ICONS, ADMIN_ICON_NAMESPACE, wrapIcon } from './admin-icons';

/** App initializer: registers the `bp:*` stroke icons. The markup is static and owned by this repo. */
export function registerAdminIcons(): void {
  const registry = inject(MatIconRegistry);
  const sanitizer = inject(DomSanitizer);

  for (const [name, markup] of Object.entries(ADMIN_ICONS)) {
    registry.addSvgIconLiteralInNamespace(
      ADMIN_ICON_NAMESPACE,
      name,
      sanitizer.bypassSecurityTrustHtml(wrapIcon(markup)),
    );
  }
}
