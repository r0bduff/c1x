// The GitHub Project board, for the deploy and publish workflows (EP-Release-Pipeline/CR-06).
//
// The rules about which cards move are in release.mjs (with tests); this file only talks to GitHub,
// through the `gh` command line that every Actions runner has. Names (project, fields, options) come
// from .github/board.json, never from the workflows. The token is the PROJECT_TOKEN secret: the
// board belongs to a personal account, which the workflow's own token can't reach.
// No npm packages: Node's standard library only.

import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

export const readBoardConfig = (path = '.github/board.json') => JSON.parse(readFileSync(path, 'utf8'));

/** Runs `gh` as the token's owner. A failure's message is gh's own, so the run summary can show it. */
function gh(token, args) {
  try {
    return execFileSync('gh', args, {
      encoding: 'utf8',
      env: { ...process.env, GH_TOKEN: token },
      stdio: ['ignore', 'pipe', 'pipe'],
    });
  } catch (error) {
    throw new Error((error.stderr || error.message).toString().trim());
  }
}

/** Numbers go as typed `-F` values, text as raw `-f`. */
function graphql(token, query, variables = {}) {
  const args = ['api', 'graphql', '-f', `query=${query}`];
  for (const [name, value] of Object.entries(variables)) args.push(typeof value === 'number' ? '-F' : '-f', `${name}=${value}`);
  const body = JSON.parse(gh(token, args));
  if (body.errors) throw new Error(body.errors.map((e) => e.message).join('; '));
  return body.data;
}

const PROJECT = `query($owner:String!,$number:Int!){
  repositoryOwner(login:$owner){ ... on ProjectV2Owner { projectV2(number:$number){
    id
    fields(first:50){ nodes{ ... on ProjectV2SingleSelectField { id name options{ id name } } } }
  } } }
}`;

const ITEMS = `query($owner:String!,$number:Int!,$release:String!,$status:String!,$cursor:String){
  repositoryOwner(login:$owner){ ... on ProjectV2Owner { projectV2(number:$number){
    items(first:100,after:$cursor){
      pageInfo{ hasNextPage endCursor }
      nodes{
        id
        content{ __typename ... on Issue { number state } }
        release: fieldValueByName(name:$release){ ... on ProjectV2ItemFieldSingleSelectValue{ name } ... on ProjectV2ItemFieldTextValue{ text } }
        status: fieldValueByName(name:$status){ ... on ProjectV2ItemFieldSingleSelectValue{ name } }
      }
    }
  } } }
}`;

const ISSUE_ITEMS = `query($owner:String!,$repo:String!,$number:Int!){
  repository(owner:$owner,name:$repo){ issue(number:$number){ projectItems(first:20){ nodes{ id project{ number } } } } }
}`;

const SET_STATUS = `mutation($project:ID!,$item:ID!,$field:ID!,$option:String!){
  updateProjectV2ItemFieldValue(input:{projectId:$project,itemId:$item,fieldId:$field,value:{singleSelectOptionId:$option}}){ projectV2Item{ id } }
}`;

/** Reads the board once; throws (with GitHub's message) if it can't be reached. */
export function openBoard(token, config) {
  const project = graphql(token, PROJECT, { owner: config.owner, number: config.projectNumber }).repositoryOwner?.projectV2;
  if (!project) throw new Error(`Project ${config.projectNumber} of ${config.owner} was not found by the token.`);
  const statusField = project.fields.nodes.find((f) => f.name === config.statusField);
  if (!statusField) throw new Error(`The board has no "${config.statusField}" field.`);

  const optionId = (name) => {
    const option = statusField.options.find((o) => o.name === name);
    if (!option) throw new Error(`The "${config.statusField}" field has no "${name}" option.`);
    return option.id;
  };

  return {
    /** Every issue on the board with its Release and Status values. */
    issues() {
      const found = [];
      let cursor = '';
      for (;;) {
        const vars = { owner: config.owner, number: config.projectNumber, release: config.releaseField, status: config.statusField };
        if (cursor) vars.cursor = cursor;
        const items = graphql(token, ITEMS, vars).repositoryOwner.projectV2.items;
        for (const node of items.nodes)
          if (node.content?.__typename === 'Issue')
            found.push({
              itemId: node.id,
              number: node.content.number,
              state: node.content.state,
              release: node.release?.name ?? node.release?.text ?? null,
              status: node.status?.name ?? null,
            });
        if (!items.pageInfo.hasNextPage) return found;
        cursor = items.pageInfo.endCursor;
      }
    },

    /** The board item of an issue (`owner/name`, number), or null if the issue isn't on this board. */
    itemFor(repo, number) {
      const [owner, name] = repo.split('/');
      const nodes = graphql(token, ISSUE_ITEMS, { owner, repo: name, number }).repository.issue?.projectItems.nodes ?? [];
      return nodes.find((n) => n.project.number === config.projectNumber)?.id ?? null;
    },

    /** Moves an item to the named Status option (`inUat` or `done` from board.json). */
    setStatus(itemId, optionName) {
      graphql(token, SET_STATUS, { project: project.id, item: itemId, field: statusField.id, option: optionId(optionName) });
    },
  };
}

export function closeIssue(token, repo, number, comment) {
  gh(token, ['issue', 'close', String(number), '--repo', repo, '--comment', comment]);
}

/** A pull request's number and body, read with the token. */
export function readPr(token, repo, number) {
  return { number, body: JSON.parse(gh(token, ['pr', 'view', String(number), '--repo', repo, '--json', 'body'])).body };
}
