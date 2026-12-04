import { useState } from 'react';
import { ChevronRight, Lock } from 'lucide-react';
import { useI18n } from '../../context/useI18n';
import HealthBadge from './HealthBadge';
import { formatPercent } from './chartTheme';
import './Insights.css';

const AlignmentNode = ({ node, level }) => {
    const { t, language } = useI18n();
    const [open, setOpen] = useState(level === 0);
    const hasChildren = node.children.length > 0 || node.hiddenChildCount > 0;

    return (
        <li className={`alignment-node level-${level}`}>
            <div className="alignment-row">
                <button
                    type="button"
                    className={`alignment-toggle${open ? ' is-open' : ''}`}
                    onClick={() => setOpen((value) => !value)}
                    disabled={!hasChildren}
                    aria-expanded={hasChildren ? open : undefined}
                    aria-label={node.title}
                >
                    <ChevronRight size={16} aria-hidden="true" />
                </button>
                <div className="alignment-info">
                    <span className="alignment-title">{node.title}</span>
                    {node.owners?.length > 0 && (
                        <span className="alignment-owners">{node.owners.join(', ')}</span>
                    )}
                </div>
                <span className="alignment-share" title={t('insights.alignment.shareHint')}>
                    {t('insights.alignment.share', { share: node.contributionPercent })}
                </span>
                <HealthBadge health={node.health} compact />
                {/* Neutral on purpose: health is the badge's job, this is only the figure. */}
                <div className="alignment-progress" role="img" aria-label={formatPercent(node.progress, language)}>
                    <span className="alignment-progress-track">
                        <span className="alignment-progress-fill" style={{ width: `${Math.min(Math.max(node.progress, 0), 100)}%` }} />
                    </span>
                    <span className="alignment-progress-value">{formatPercent(node.progress, language)}</span>
                </div>
            </div>

            {open && hasChildren && (
                <ul className="alignment-children">
                    {node.children.map((child) => (
                        <AlignmentNode key={`${level}-${child.id}`} node={child} level={level + 1} />
                    ))}
                    {node.hiddenChildCount > 0 && (
                        <li className="alignment-hidden">
                            <Lock size={14} aria-hidden="true" />
                            {t('insights.alignment.hidden', { count: node.hiddenChildCount })}
                        </li>
                    )}
                </ul>
            )}
            {open && level === 0 && !hasChildren && (
                <p className="alignment-hidden">{t('insights.alignment.noLinks')}</p>
            )}
        </li>
    );
};

/** Company objective, the objectives linked to it, and their key results. */
const AlignmentTree = ({ nodes = [] }) => {
    const { t } = useI18n();

    if (nodes.length === 0) {
        return <p className="insights-empty">{t('insights.alignment.none')}</p>;
    }

    return (
        <ul className="alignment-tree">
            {nodes.map((node) => (
                <AlignmentNode key={node.id} node={node} level={0} />
            ))}
        </ul>
    );
};

export default AlignmentTree;
