/**
 * Organization Tree Page
 * 
 * Displays hierarchical organization structure
 * Shows current user and their subordinates in a tree view
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { userService } from '../../services';
import { MOCK_MODE, DEMO_USERS } from '../../config/api';
import {
    Network,
    RefreshCw,
    AlertCircle,
    ChevronDown,
    ChevronRight,
    User,
    Users,
    X,
    Building2,
    Crown,
    Briefcase
} from 'lucide-react';
import './OrganizationTree.css';

/**
 * Walks one person's reporting line into a tree, depth-first.
 *
 * Outside the component on purpose: it reads nothing from it, and a
 * useCallback that recurses would be naming itself before its own
 * declaration finishes.
 */
const buildSubordinateTree = async (userId, depth = 0, maxDepth = 5) => {
    if (depth >= maxDepth) return null;

    try {
        let userData;
        let subordinates = [];

        if (MOCK_MODE) {
            // Mock mode: build tree from DEMO_USERS
            const user = DEMO_USERS.find(u => u.id === userId);
            if (!user) return null;

            userData = {
                id: user.id,
                firstName: user.firstName,
                lastName: user.lastName,
                departmentName: user.departmentName,
                roles: user.roles
            };

            // Find subordinates (users whose managerId matches this userId)
            const directReports = DEMO_USERS.filter(u => u.managerId === userId);
            for (const sub of directReports) {
                const subTree = await buildSubordinateTree(sub.id, depth + 1, maxDepth);
                if (subTree) {
                    subordinates.push(subTree);
                }
            }
        } else {
            // Real API mode
            const userResult = await userService.getById(userId);
            userData = userResult.Data || userResult.data;

            const subResult = await userService.getSubordinates(userId);
            const subList = subResult.Data || subResult.data || [];

            for (const sub of subList) {
                const subTree = await buildSubordinateTree(sub.id, depth + 1, maxDepth);
                if (subTree) {
                    subordinates.push(subTree);
                }
            }
        }

        return {
            ...userData,
            subordinates,
            hasSubordinates: subordinates.length > 0
        };
    } catch (err) {
        console.error(`Error building tree for user ${userId}:`, err);
        return null;
    }
};

const OrganizationTree = () => {
    const { getUserId, getUserName } = useAuth();
    const [treeData, setTreeData] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [expandedNodes, setExpandedNodes] = useState(new Set());

    const fetchOrganizationTree = useCallback(async () => {
        setLoading(true);
        setError(null);

        try {
            const currentUserId = parseInt(getUserId());
            if (!currentUserId) {
                setError('User ID not found.');
                return;
            }

            const tree = await buildSubordinateTree(currentUserId);
            if (tree) {
                setTreeData(tree);
                // Auto-expand current user
                setExpandedNodes(new Set([currentUserId]));
            } else {
                setError('Could not build organization tree.');
            }
        } catch (err) {
            console.error('Error fetching organization tree:', err);
            setError('Error loading organization tree.');
        } finally {
            setLoading(false);
        }
    }, [getUserId]);

    useEffect(() => {
        fetchOrganizationTree();
    }, [fetchOrganizationTree]);

    const toggleNode = (nodeId) => {
        setExpandedNodes(prev => {
            const newSet = new Set(prev);
            if (newSet.has(nodeId)) {
                newSet.delete(nodeId);
            } else {
                newSet.add(nodeId);
            }
            return newSet;
        });
    };



    const getRoleIcon = (roles) => {
        if (!roles || roles.length === 0) return User;
        if (roles.includes('Admin')) return Crown;
        if (roles.includes('Manager')) return Briefcase;
        return User;
    };

    const getRoleBadgeClass = (roles) => {
        if (!roles || roles.length === 0) return 'role-user';
        if (roles.includes('Admin')) return 'role-admin';
        if (roles.includes('Manager')) return 'role-manager';
        return 'role-user';
    };

    const countTotalSubordinates = (node) => {
        if (!node || !node.subordinates) return 0;
        let count = node.subordinates.length;
        node.subordinates.forEach(sub => {
            count += countTotalSubordinates(sub);
        });
        return count;
    };

    const renderTreeNode = (node, level = 0, isLast = true, parentPath = '') => {
        if (!node) return null;

        const isExpanded = expandedNodes.has(node.id);
        const hasChildren = node.subordinates && node.subordinates.length > 0;
        const RoleIcon = getRoleIcon(node.roles || node.role);
        const currentUserId = parseInt(getUserId());
        const isCurrentUser = node.id === currentUserId;
        const nodePath = parentPath ? `${parentPath}-${node.id}` : `${node.id}`;

        return (
            <div key={node.id} className={`tree-node-wrapper level-${level}`}>
                <div
                    className={`tree-node ${isCurrentUser ? 'current-user' : ''} ${isExpanded ? 'expanded' : ''} ${hasChildren ? 'clickable' : ''}`}
                    style={{ '--node-level': level }}
                    onClick={() => hasChildren && toggleNode(node.id)}
                    role={hasChildren ? 'button' : undefined}
                    tabIndex={hasChildren ? 0 : undefined}
                    onKeyDown={(e) => {
                        if (hasChildren && (e.key === 'Enter' || e.key === ' ')) {
                            e.preventDefault();
                            toggleNode(node.id);
                        }
                    }}
                >
                    {/* Tree line connector */}
                    {level > 0 && (
                        <div className="tree-connector">
                            <div className={`connector-line ${isLast ? 'last' : ''}`} />
                        </div>
                    )}

                    {/* Expand/Collapse indicator */}
                    <div className={`tree-toggle ${hasChildren ? 'has-children' : 'no-children'}`}>
                        {hasChildren ? (
                            isExpanded ? <ChevronDown size={16} /> : <ChevronRight size={16} />
                        ) : (
                            <div className="toggle-dot" />
                        )}
                    </div>

                    {/* Node content */}
                    <div className="tree-node-content">
                        <div className={`node-avatar ${getRoleBadgeClass(node.roles || node.role)}`}>
                            <RoleIcon size={18} />
                        </div>
                        <div className="node-info">
                            <div className="node-name">
                                {node.firstName} {node.lastName}
                                {isCurrentUser && <span className="you-badge">You</span>}
                            </div>
                            <div className="node-meta">
                                <span className="node-department">
                                    <Building2 size={12} />
                                    {node.departmentName || 'No Department'}
                                </span>
                                {hasChildren && (
                                    <span className="node-subordinate-count">
                                        <Users size={12} />
                                        {node.subordinates.length} direct reports
                                    </span>
                                )}
                            </div>
                        </div>
                        {/* Role badges */}
                        <div className="node-roles">
                            {(node.roles || node.role || []).map((role, idx) => (
                                <span
                                    key={idx}
                                    className={`role-badge ${getRoleBadgeClass([role])}`}
                                >
                                    {role}
                                </span>
                            ))}
                        </div>
                        {/* Expand indicator on the right */}
                        {hasChildren && (
                            <div className="expand-indicator">
                                {isExpanded ? <ChevronDown size={20} /> : <ChevronRight size={20} />}
                            </div>
                        )}
                    </div>
                </div>

                {/* Render children */}
                {hasChildren && isExpanded && (
                    <div className="tree-children">
                        {node.subordinates.map((child, index) =>
                            renderTreeNode(
                                child,
                                level + 1,
                                index === node.subordinates.length - 1,
                                nodePath
                            )
                        )}
                    </div>
                )}
            </div>
        );
    };

    if (loading) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    const totalSubordinates = treeData ? countTotalSubordinates(treeData) : 0;

    return (
        <div className="org-tree-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <Network size={32} className="title-icon" />
                        Organization Tree
                    </h1>
                    <div className="header-actions">

                        <button
                            className="btn btn-secondary"
                            onClick={fetchOrganizationTree}
                        >
                            <RefreshCw size={18} />
                            Refresh
                        </button>
                    </div>
                </div>
                <p className="page-subtitle">
                    View your organization structure and team. Only your direct reports are shown.
                </p>
            </div>

            {/* Stats */}
            <div className="org-stats">
                <div className="stat-card card">
                    <User size={24} />
                    <div className="stat-info">
                        <span className="stat-value">{getUserName() || 'User'}</span>
                        <span className="stat-label">You</span>
                    </div>
                </div>
                <div className="stat-card card">
                    <Users size={24} />
                    <div className="stat-info">
                        <span className="stat-value">{totalSubordinates}</span>
                        <span className="stat-label">Total Subordinates</span>
                    </div>
                </div>
                <div className="stat-card card">
                    <Network size={24} />
                    <div className="stat-info">
                        <span className="stat-value">{treeData?.subordinates?.length || 0}</span>
                        <span className="stat-label">Direct Reports</span>
                    </div>
                </div>
            </div>

            {/* Error Message */}
            {error && (
                <div className="error-message">
                    <AlertCircle size={20} />
                    <span>{error}</span>
                    <button
                        className="btn btn-sm btn-ghost"
                        onClick={() => setError(null)}
                    >
                        <X size={16} />
                    </button>
                </div>
            )}

            {/* Organization Tree */}
            {treeData ? (
                <div className="org-tree-container card">
                    <div className="tree-wrapper">
                        {renderTreeNode(treeData)}
                    </div>
                </div>
            ) : (
                <div className="empty-state card">
                    <Network size={64} />
                    <h3>Organization Not Found</h3>
                    <p>Could not load your organization tree or you have no direct reports.</p>
                </div>
            )}
        </div>
    );
};

export default OrganizationTree;
