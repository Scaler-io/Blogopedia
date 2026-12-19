import styles from './post-cover-figure.module.scss';

const NODE_TONES = ['surface', 'accent', 'nav'] as const;

interface DiagramProps {
  labels: readonly string[];
  width: number;
  height: number;
  fontSize: number;
  caption?: string;
  className?: string;
}

function CoverDiagram({ labels, width, height, fontSize, caption, className }: DiagramProps) {
  const pad = width * 0.03;
  const gap = width * 0.08;
  const nodeWidth = (width - pad * 2 - gap * 2) / 3;
  const centerY = caption ? (height - fontSize * 2.2) / 2 : height / 2;
  const outerHeight = height * (caption ? 0.38 : 0.5);
  const innerHeight = height * (caption ? 0.52 : 0.66);

  const nodes = labels.map((label, index) => {
    const nodeHeight = index === 1 ? innerHeight : outerHeight;
    const estimatedTextWidth = label.length * fontSize * 0.56;
    const maxTextWidth = nodeWidth - fontSize;
    return {
      label,
      tone: NODE_TONES[index] ?? 'surface',
      x: pad + index * (nodeWidth + gap),
      y: centerY - nodeHeight / 2,
      height: nodeHeight,
      textLength: estimatedTextWidth > maxTextWidth ? maxTextWidth : undefined,
    };
  });

  return (
    <svg
      viewBox={`0 0 ${width} ${height}`}
      className={`${styles.diagram} ${className ?? ''}`}
      aria-hidden="true"
      focusable="false"
    >
      {nodes.map((node, index) => {
        const next = nodes[index + 1];
        return (
          <g key={`${node.label}-${index}`}>
            <rect
              x={node.x}
              y={node.y}
              width={nodeWidth}
              height={node.height}
              rx={8}
              strokeWidth={1.5}
              className={styles[`node-${node.tone}`]}
            />
            <text
              x={node.x + nodeWidth / 2}
              y={centerY}
              dominantBaseline="middle"
              textAnchor="middle"
              fontSize={fontSize}
              textLength={node.textLength}
              lengthAdjust={node.textLength ? 'spacingAndGlyphs' : undefined}
              className={styles[`label-${node.tone}`]}
            >
              {node.label}
            </text>
            {next ? (
              <>
                <path
                  d={`M${node.x + nodeWidth + 4} ${centerY}H${next.x - 4}`}
                  className={styles.arrow}
                />
                <path d={`m${next.x - 8} ${centerY - 4} 4 4-4 4`} className={styles.arrow} />
              </>
            ) : null}
          </g>
        );
      })}
      {caption ? (
        <text
          x={width / 2}
          y={height - fontSize * 0.8}
          textAnchor="middle"
          fontSize={fontSize * 0.9}
          className={styles.caption}
        >
          {caption}
        </text>
      ) : null}
    </svg>
  );
}

function buildLabels(tagNames: readonly string[], categoryName: string): string[] {
  const labels = tagNames.slice(0, 3).map((name) => `#${name}`);
  for (const fallback of [categoryName, 'Blogopedia']) {
    if (labels.length < 3) {
      labels.push(fallback);
    }
  }
  return labels;
}

export interface PostCoverFigureProps {
  tagNames: readonly string[];
  categoryName: string;
  variant: 'card' | 'article';
  caption: string;
}

export function PostCoverFigure({
  tagNames,
  categoryName,
  variant,
  caption,
}: PostCoverFigureProps) {
  const labels = buildLabels(tagNames, categoryName);

  if (variant === 'card') {
    return (
      <div className={styles.cardFrame} role="img" aria-label={`${categoryName} cover: ${caption}`}>
        <CoverDiagram labels={labels} width={320} height={156} fontSize={11} caption={caption} />
      </div>
    );
  }

  return (
    <figure className={styles.articleFrame}>
      <div role="img" aria-label={`${categoryName} cover: ${labels.join(', ')}`}>
        <CoverDiagram
          labels={labels}
          width={640}
          height={140}
          fontSize={13}
          className={styles.wide}
        />
        <CoverDiagram
          labels={labels}
          width={300}
          height={96}
          fontSize={10}
          className={styles.compact}
        />
      </div>
      <figcaption className={styles.figcaption}>{caption}</figcaption>
    </figure>
  );
}
