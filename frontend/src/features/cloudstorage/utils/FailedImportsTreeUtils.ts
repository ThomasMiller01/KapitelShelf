import type { FailedCloudFileImportDTO } from "../../../lib/api/KapitelShelf.Api/api";

export interface FailedImportsTreeNode {
  id: string;
  label: string;

  // only for files
  file?: FailedCloudFileImportDTO;

  // the folder of a file, that is not shown as its own node
  folderLabel?: string;

  // only for folders
  children?: FailedImportsTreeNode[];
  fileIds?: string[];
}

interface Folder {
  name: string;
  path: string;
  folders: Map<string, Folder>;
  files: FailedCloudFileImportDTO[];
}

const byLabel = (
  a: FailedImportsTreeNode,
  b: FailedImportsTreeNode
): number => a.label.localeCompare(b.label, undefined, { numeric: true });

const toFileNode = (
  file: FailedCloudFileImportDTO
): FailedImportsTreeNode => ({
  id: file.id ?? "",
  label: file.fileName ?? "",
  file,
});

const toFolderNode = (folder: Folder, prefix = ""): FailedImportsTreeNode => {
  const label = prefix + folder.name;

  // merge folders that only lead to another folder
  if (folder.files.length === 0 && folder.folders.size === 1) {
    const [child] = folder.folders.values();
    return toFolderNode(child, `${label} / `);
  }

  const children = toChildren(folder);
  return {
    id: `folder:${folder.path}`,
    label,
    children,
    fileIds: children.flatMap((x) => x.fileIds ?? [x.id]),
  };
};

// show the only file of a folder in the same line as its folder
const mergeSingleFile = (
  node: FailedImportsTreeNode
): FailedImportsTreeNode => {
  const [child, ...others] = node.children ?? [];
  return child?.file && others.length === 0
    ? { ...child, folderLabel: node.label }
    : node;
};

const toChildren = (folder: Folder): FailedImportsTreeNode[] => {
  const nodes = [...folder.folders.values()].map((x) => toFolderNode(x));

  return [
    ...nodes.sort(byLabel).map(mergeSingleFile),
    ...folder.files.map(toFileNode).sort(byLabel),
  ];
};

export const BuildFailedImportsTree = (
  files: FailedCloudFileImportDTO[]
): FailedImportsTreeNode[] => {
  const root: Folder = { name: "", path: "", folders: new Map(), files: [] };

  for (const file of files) {
    let folder = root;
    for (const name of (file.folder ?? "").split("/").filter(Boolean)) {
      let child = folder.folders.get(name);
      if (!child) {
        child = {
          name,
          path: `${folder.path}/${name}`,
          folders: new Map(),
          files: [],
        };
        folder.folders.set(name, child);
      }
      folder = child;
    }
    folder.files.push(file);
  }

  return toChildren(root);
};

export const GetFolders = (
  nodes: FailedImportsTreeNode[]
): FailedImportsTreeNode[] =>
  nodes.flatMap((x) => (x.children ? [x, ...GetFolders(x.children)] : []));
